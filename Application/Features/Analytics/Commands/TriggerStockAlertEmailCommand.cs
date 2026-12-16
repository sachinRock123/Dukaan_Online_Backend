using Application.Features.Analytics.DTOs;
using Application.Interfaces;
using Application.Interfaces.IEmailService;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Analytics.Commands
{
    public class TriggerStockAlertEmailResult
    {
        public bool HasLowStock { get; set; }
        public string Message { get; set; } = string.Empty;
        public TriggerStockAlertEmailResponse? Response { get; set; }
    }

    public record TriggerStockAlertEmailCommand(string? UserEmail) : IRequest<TriggerStockAlertEmailResult>;

    public class TriggerStockAlertEmailCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService) : IRequestHandler<TriggerStockAlertEmailCommand, TriggerStockAlertEmailResult>
    {
        public async Task<TriggerStockAlertEmailResult> Handle(TriggerStockAlertEmailCommand request, CancellationToken cancellationToken)
        {
            var tenantId = dbContext.CurrentTenantId;
            var tenant = await dbContext.Tenants
                .Include(t => t.Settings)
                .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);

            var sizes = await dbContext.Sizes.ToDictionaryAsync(s => s.SizeId, s => s.SizeName, cancellationToken);

            var lowStockVariants = await dbContext.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Color)
                .Include(v => v.ProductVariantSizes)
                .Where(v => v.Inventory <= 5)
                .OrderBy(v => v.Inventory)
                .ToListAsync(cancellationToken);

            if (lowStockVariants.Count == 0)
            {
                return new TriggerStockAlertEmailResult
                {
                    HasLowStock = false,
                    Message = "All inventory stock levels are healthy (> 5 units). No alert required.",
                    Response = null
                };
            }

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

            // Resolve recipient email
            var recipientEmail = tenant?.Settings?.SupportEmail;
            if (string.IsNullOrWhiteSpace(recipientEmail))
            {
                recipientEmail = request.UserEmail;
            }
            if (string.IsNullOrWhiteSpace(recipientEmail))
            {
                recipientEmail = "seller@dukaanonline.com";
            }

            var storeName = tenant?.StoreName ?? "DukaanOnline Store";

            _ = Task.Run(async () =>
            {
                try
                {
                    await emailService.SendLowStockAlertEmail(recipientEmail, storeName, lowStockDtos);
                }
                catch
                {
                    // Non-blocking
                }
            });

            return new TriggerStockAlertEmailResult
            {
                HasLowStock = true,
                Message = $"Low stock digest sent to {recipientEmail} ({lowStockDtos.Count} critical SKUs).",
                Response = new TriggerStockAlertEmailResponse
                {
                    Recipient = recipientEmail,
                    CriticalItemsCount = lowStockDtos.Count,
                    DispatchedAt = DateTime.UtcNow
                }
            };
        }
    }
}
