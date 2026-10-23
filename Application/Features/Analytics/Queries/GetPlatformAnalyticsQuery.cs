using Application.Features.Analytics.DTOs;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Analytics.Queries
{
    public record GetPlatformAnalyticsQuery : IRequest<PlatformAnalyticsResponse>;

    public class GetPlatformAnalyticsQueryHandler(IApplicationDbcontext dbContext) : IRequestHandler<GetPlatformAnalyticsQuery, PlatformAnalyticsResponse>
    {
        public async Task<PlatformAnalyticsResponse> Handle(GetPlatformAnalyticsQuery request, CancellationToken cancellationToken)
        {
            // SuperAdmin platform-wide overview (ignore tenant filters for global metrics)
            var orders = await dbContext.Order
                .IgnoreQueryFilters()
                .ToListAsync(cancellationToken);

            var tenants = await dbContext.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .ToListAsync(cancellationToken);

            var products = await dbContext.Product
                .IgnoreQueryFilters()
                .Include(p => p.ProductVariants)
                .ToListAsync(cancellationToken);

            var validOrders = orders.Where(o => !string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();

            var gmv = validOrders.Sum(o => o.Total);
            var platformRevenue = Math.Round(gmv * 0.05m, 2); // 5% marketplace take-rate
            var totalOrders = orders.Count;
            var completedOrders = orders.Count(o => string.Equals(o.Status, "Delivered", StringComparison.OrdinalIgnoreCase));
            var cancelledOrders = orders.Count(o => string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase));

            var totalStores = tenants.Count;
            var activeStores = tenants.Count(t => t.Status == TenantStatus.Active);
            var totalProducts = products.Count;
            var totalStockUnits = products.SelectMany(p => p.ProductVariants).Sum(v => v.Inventory);

            // Tenant Leaderboard
            var tenantMap = tenants.ToDictionary(t => t.TenantId, t => t);
            var tenantLeaderboard = orders
                .GroupBy(o => o.TenantId)
                .Select(g =>
                {
                    tenantMap.TryGetValue(g.Key, out var tenant);
                    var validTenantOrders = g.Where(o => !string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
                    return new TenantPerformanceDto
                    {
                        TenantId = g.Key,
                        StoreName = tenant?.StoreName ?? $"Store #{g.Key}",
                        Slug = tenant?.Slug ?? $"tenant-{g.Key}",
                        TotalOrders = g.Count(),
                        GrossMerchandiseValue = validTenantOrders.Sum(o => o.Total),
                        ActiveProducts = products.Count(p => p.TenantId == g.Key)
                    };
                })
                .OrderByDescending(t => t.GrossMerchandiseValue)
                .ToList();

            // Monthly Trend (Last 6 Months)
            var now = DateTime.UtcNow;
            var monthlyTrend = Enumerable.Range(0, 6)
                .Select(i => now.AddMonths(-i))
                .OrderBy(d => d)
                .Select(d =>
                {
                    var monthOrders = validOrders.Where(o => o.OrderDate.Year == d.Year && o.OrderDate.Month == d.Month).ToList();
                    return new TrendPointDto
                    {
                        Label = d.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                        OrderCount = monthOrders.Count,
                        Amount = monthOrders.Sum(o => o.Total)
                    };
                })
                .ToList();

            // Order Status Distribution
            var statusCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Paid"] = orders.Count(o => string.Equals(o.Status, "Paid", StringComparison.OrdinalIgnoreCase)),
                ["Processing"] = orders.Count(o => string.Equals(o.Status, "Processing", StringComparison.OrdinalIgnoreCase)),
                ["Dispatched"] = orders.Count(o => string.Equals(o.Status, "Dispatched", StringComparison.OrdinalIgnoreCase) || string.Equals(o.Status, "In Transit", StringComparison.OrdinalIgnoreCase)),
                ["Delivered"] = completedOrders,
                ["Cancelled"] = cancelledOrders
            };

            return new PlatformAnalyticsResponse
            {
                GrossMerchandiseValue = gmv,
                PlatformRevenue = platformRevenue,
                PlatformTakeRatePercentage = 5.0m,
                TotalOrders = totalOrders,
                CompletedOrders = completedOrders,
                CancelledOrders = cancelledOrders,
                TotalStores = totalStores,
                ActiveStores = activeStores,
                TotalProducts = totalProducts,
                TotalStockUnits = totalStockUnits,
                TenantLeaderboard = tenantLeaderboard,
                MonthlyTrend = monthlyTrend,
                OrderStatusDistribution = statusCounts
            };
        }
    }
}
