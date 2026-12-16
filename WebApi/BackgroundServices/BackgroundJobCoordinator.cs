using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Interfaces;
using Application.Interfaces;
using Application.Interfaces.IEmailService;
using Domain.Entities;
using InfraStructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WebApi.BackgroundServices
{
    public class BackgroundJobCoordinator : IBackgroundJobCoordinator
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<BackgroundJobCoordinator> _logger;
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private bool _isRunning;
        private DateTime? _lastRunUtc;
        private DateTime? _nextRunUtc;
        private int _runCount;
        private string? _lastExecutionSummary;
        private string? _lastError;

        public BackgroundJobCoordinator(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<BackgroundJobCoordinator> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;

            var intervalHours = _configuration.GetValue<int>("BackgroundJobs:IntervalHours", 24);
            _nextRunUtc = DateTime.UtcNow.AddHours(intervalHours);
        }

        public BackgroundJobStatusDto GetStatus()
        {
            var isEnabled = _configuration.GetValue<bool>("BackgroundJobs:Enabled", true);
            var intervalHours = _configuration.GetValue<int>("BackgroundJobs:IntervalHours", 24);
            var threshold = _configuration.GetValue<int>("BackgroundJobs:LowStockThreshold", 5);

            return new BackgroundJobStatusDto
            {
                IsEnabled = isEnabled,
                IsRunning = _isRunning,
                IntervalHours = intervalHours,
                LowStockThreshold = threshold,
                LastRunUtc = _lastRunUtc,
                NextRunUtc = _nextRunUtc,
                RunCount = _runCount,
                LastExecutionSummary = _lastExecutionSummary,
                LastError = _lastError
            };
        }

        public async Task<BackgroundJobExecutionResult> TriggerRunNowAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Background operations manual execution triggered.");
            return await RunScheduledOperationsAsync(cancellationToken);
        }

        public async Task<BackgroundJobExecutionResult> RunScheduledOperationsAsync(CancellationToken cancellationToken = default)
        {
            var isEnabled = _configuration.GetValue<bool>("BackgroundJobs:Enabled", true);
            if (!isEnabled)
            {
                _logger.LogInformation("Background operations are disabled in configuration.");
                return new BackgroundJobExecutionResult
                {
                    Success = false,
                    ExecutedAtUtc = DateTime.UtcNow,
                    Summary = "Background operations are disabled in configuration."
                };
            }

            if (!await _semaphore.WaitAsync(0, cancellationToken))
            {
                _logger.LogWarning("Background operations already running. Skipping concurrent run.");
                return new BackgroundJobExecutionResult
                {
                    Success = false,
                    ExecutedAtUtc = DateTime.UtcNow,
                    Summary = "A background operations cycle is currently in progress."
                };
            }

            _isRunning = true;
            var executedAt = DateTime.UtcNow;
            var intervalHours = _configuration.GetValue<int>("BackgroundJobs:IntervalHours", 24);
            var threshold = _configuration.GetValue<int>("BackgroundJobs:LowStockThreshold", 5);

            try
            {
                _logger.LogInformation("Starting scheduled background operations cycle at {Time} UTC.", executedAt);

                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();

                // Enable SuperAdmin mode so background coordinator can scan across all tenants
                tenantContext.SetSuperAdminMode(true);

                // 1. Process Multi-Tenant Low-Stock Alerts
                var activeTenants = await dbContext.Tenants
                    .Include(t => t.Settings)
                    .Include(t => t.OwnerCustomer)
                    .Where(t => t.Status == TenantStatus.Active)
                    .ToListAsync(cancellationToken);

                var sizes = await dbContext.Sizes.ToDictionaryAsync(s => s.SizeId, s => s.SizeName, cancellationToken);
                var dispatchedAlerts = 0;
                var totalLowStockSkus = 0;

                foreach (var tenant in activeTenants)
                {
                    try
                    {
                        var lowStockVariants = await dbContext.ProductVariants
                            .IgnoreQueryFilters()
                            .Include(v => v.Product)
                            .Include(v => v.Color)
                            .Include(v => v.ProductVariantSizes)
                            .Where(v => v.Product != null && v.Product.TenantId == tenant.TenantId && v.Inventory <= threshold)
                            .OrderBy(v => v.Inventory)
                            .ToListAsync(cancellationToken);

                        if (lowStockVariants.Count > 0)
                        {
                            totalLowStockSkus += lowStockVariants.Count;

                            var lowStockDtos = lowStockVariants.Select(v =>
                            {
                                var sizeId = v.ProductVariantSizes?.FirstOrDefault()?.SizeId ?? 0;
                                sizes.TryGetValue(sizeId, out var sizeName);

                                return new LowStockAlertItemDto
                                {
                                    ProductId = v.ProductId,
                                    ProductName = v.Product?.Name ?? $"Item #{v.ProductId}",
                                    ProductVariantId = v.ProductVariantId,
                                    ColorName = v.Color?.ColorName,
                                    SizeName = sizeName ?? (sizeId > 0 ? sizeId.ToString() : null),
                                    CurrentInventory = v.Inventory,
                                    Price = v.SalePrice > 0 ? v.SalePrice : v.Price
                                };
                            }).ToList();

                            // Determine recipient email
                            var recipientEmail = tenant.Settings?.SupportEmail;
                            if (string.IsNullOrWhiteSpace(recipientEmail))
                            {
                                recipientEmail = tenant.OwnerCustomer?.Email;
                            }
                            if (string.IsNullOrWhiteSpace(recipientEmail))
                            {
                                recipientEmail = "seller@dukaanonline.com";
                            }

                            await emailService.SendLowStockAlertEmail(recipientEmail, tenant.StoreName, lowStockDtos);
                            dispatchedAlerts++;
                            _logger.LogInformation("Low-stock email alert dispatched for store '{StoreName}' to {Email} ({Count} SKUs).",
                                tenant.StoreName, recipientEmail, lowStockVariants.Count);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to dispatch low-stock alerts for tenant {TenantId} ({StoreName}).",
                            tenant.TenantId, tenant.StoreName);
                    }
                }

                // 2. Process Expired Promotional Coupon Cleanup
                var expiredCoupons = await dbContext.Coupons
                    .IgnoreQueryFilters()
                    .Where(c => c.IsActive && c.ValidUntil < executedAt)
                    .ToListAsync(cancellationToken);

                var deactivatedCoupons = 0;
                if (expiredCoupons.Count > 0)
                {
                    foreach (var coupon in expiredCoupons)
                    {
                        coupon.IsActive = false;
                    }
                    await dbContext.SaveChangesAsync(cancellationToken);
                    deactivatedCoupons = expiredCoupons.Count;
                    _logger.LogInformation("Deactivated {Count} expired promotional coupon(s).", deactivatedCoupons);
                }

                // 3. Process Overdue Invoices & Grace Period Policy (7 Days)
                var gracePeriodThreshold = executedAt.AddDays(-7);
                var overdueInvoices = await dbContext.PlatformInvoices
                    .IgnoreQueryFilters()
                    .Include(i => i.Tenant)
                    .Where(i => (i.Status == PlatformInvoiceStatus.Sent || i.Status == PlatformInvoiceStatus.Overdue) && i.DueDate < gracePeriodThreshold)
                    .ToListAsync(cancellationToken);

                var overdueAlertsCount = 0;
                if (overdueInvoices.Count > 0)
                {
                    foreach (var invoice in overdueInvoices)
                    {
                        if (invoice.Status != PlatformInvoiceStatus.Overdue)
                        {
                            invoice.Status = PlatformInvoiceStatus.Overdue;
                        }

                        // Check if an alert was already logged within the last 24 hours
                        var recentAlertExists = await dbContext.TenantAuditLogs
                            .AnyAsync(l => l.TenantId == invoice.TenantId &&
                                           l.Action == "INVOICE_OVERDUE_ALERT" &&
                                           l.CreatedAt >= executedAt.AddHours(-24), cancellationToken);

                        if (!recentAlertExists)
                        {
                            var audit = new TenantAuditLog
                            {
                                TenantId = invoice.TenantId,
                                ActorUserId = 1, // System administrator user
                                Action = "INVOICE_OVERDUE_ALERT",
                                Details = $"Invoice #{invoice.InvoiceNumber} (₹{invoice.TotalAmount}) is overdue beyond the 7-day grace period. Due date was {invoice.DueDate:yyyy-MM-dd}. Flagged for Super Admin hold evaluation.",
                                IpAddress = "background-service",
                                PreviousStateJson = System.Text.Json.JsonSerializer.Serialize(new { invoice.Status, invoice.DueDate }),
                                NewStateJson = System.Text.Json.JsonSerializer.Serialize(new { Status = "Overdue", GracePeriodExceeded = true }),
                                CreatedAt = executedAt
                            };
                            await dbContext.TenantAuditLogs.AddAsync(audit, cancellationToken);
                            overdueAlertsCount++;
                        }
                    }
                    await dbContext.SaveChangesAsync(cancellationToken);
                    if (overdueAlertsCount > 0)
                    {
                        _logger.LogWarning("Recorded {Count} overdue invoice alert(s) past the 7-day grace period.", overdueAlertsCount);
                    }
                }

                // Update Telemetry
                _lastRunUtc = executedAt;
                _nextRunUtc = executedAt.AddHours(intervalHours);
                _runCount++;
                _lastError = null;

                var summary = $"Processed {activeTenants.Count} store(s). Dispatched {dispatchedAlerts} low-stock digest email(s) covering {totalLowStockSkus} SKU(s). Deactivated {deactivatedCoupons} expired coupon(s). Flagged {overdueAlertsCount} overdue invoice alert(s).";
                _lastExecutionSummary = summary;

                _logger.LogInformation("Scheduled background operations completed successfully: {Summary}", summary);

                return new BackgroundJobExecutionResult
                {
                    Success = true,
                    ExecutedAtUtc = executedAt,
                    TenantsProcessed = activeTenants.Count,
                    LowStockAlertsDispatched = dispatchedAlerts,
                    ExpiredCouponsDeactivated = deactivatedCoupons,
                    Summary = summary
                };
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                _logger.LogError(ex, "Error occurred during scheduled background operations run.");
                return new BackgroundJobExecutionResult
                {
                    Success = false,
                    ExecutedAtUtc = executedAt,
                    ErrorMessage = ex.Message,
                    Summary = $"Background operations run failed: {ex.Message}"
                };
            }
            finally
            {
                _isRunning = false;
                _semaphore.Release();
            }
        }
    }
}
