using Application.Features.Analytics.DTOs;
using Application.Interfaces;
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
    public record GetSellerAnalyticsQuery : IRequest<SellerAnalyticsResponse>;

    public class GetSellerAnalyticsQueryHandler(IApplicationDbcontext dbContext) : IRequestHandler<GetSellerAnalyticsQuery, SellerAnalyticsResponse>
    {
        public async Task<SellerAnalyticsResponse> Handle(GetSellerAnalyticsQuery request, CancellationToken cancellationToken)
        {
            // Scoped to current store tenant via tenant query filters
            var orders = await dbContext.Order
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.ProductVariants)
                .ToListAsync(cancellationToken);

            var products = await dbContext.Product
                .Include(p => p.ProductVariants)
                    .ThenInclude(v => v.Color)
                .ToListAsync(cancellationToken);

            var variants = products.SelectMany(p => p.ProductVariants).ToList();

            var validOrders = orders.Where(o => !string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
            var totalRevenue = validOrders.Sum(o => o.Total);
            var totalOrders = orders.Count;
            var aov = totalOrders > 0 ? Math.Round(totalRevenue / totalOrders, 2) : 0m;

            // Inventory Health Matrix
            var inStockCount = variants.Count(v => v.Inventory > 5);
            var lowStockCount = variants.Count(v => v.Inventory > 0 && v.Inventory <= 5);
            var outOfStockCount = variants.Count(v => v.Inventory == 0);

            // Top Selling SKUs
            var topProducts = validOrders
                .SelectMany(o => o.OrderItems)
                .GroupBy(i => i.ProductId)
                .Select(g =>
                {
                    var prod = products.FirstOrDefault(p => p.ProductId == g.Key);
                    var primaryVariant = prod?.ProductVariants?.FirstOrDefault();
                    return new TopProductDto
                    {
                        ProductId = g.Key,
                        ProductName = prod?.Name ?? $"Product #{g.Key}",
                        ImageUrl = primaryVariant?.Image?.FirstOrDefault() ?? "/default-image.jpg",
                        UnitsSold = g.Sum(i => i.Quantity),
                        Revenue = g.Sum(i => i.Price * i.Quantity),
                        RemainingStock = prod?.ProductVariants?.Sum(v => v.Inventory) ?? 0
                    };
                })
                .OrderByDescending(p => p.Revenue)
                .Take(5)
                .ToList();

            // Daily Sales Trend (Last 14 days)
            var today = DateTime.UtcNow.Date;
            var recentSalesTrend = Enumerable.Range(0, 14)
                .Select(i => today.AddDays(-i))
                .OrderBy(d => d)
                .Select(d =>
                {
                    var dayOrders = validOrders.Where(o => o.OrderDate.Date == d).ToList();
                    return new TrendPointDto
                    {
                        Label = d.ToString("dd MMM", CultureInfo.InvariantCulture),
                        OrderCount = dayOrders.Count,
                        Amount = dayOrders.Sum(o => o.Total)
                    };
                })
                .ToList();

            // Status Breakdown
            var statusCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Paid"] = orders.Count(o => string.Equals(o.Status, "Paid", StringComparison.OrdinalIgnoreCase)),
                ["Processing"] = orders.Count(o => string.Equals(o.Status, "Processing", StringComparison.OrdinalIgnoreCase)),
                ["Dispatched"] = orders.Count(o => string.Equals(o.Status, "Dispatched", StringComparison.OrdinalIgnoreCase) || string.Equals(o.Status, "In Transit", StringComparison.OrdinalIgnoreCase)),
                ["Delivered"] = orders.Count(o => string.Equals(o.Status, "Delivered", StringComparison.OrdinalIgnoreCase)),
                ["Cancelled"] = orders.Count(o => string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            };

            return new SellerAnalyticsResponse
            {
                TotalRevenue = totalRevenue,
                TotalOrders = totalOrders,
                AverageOrderValue = aov,
                InventoryHealth = new InventoryHealthDto
                {
                    TotalProducts = products.Count,
                    TotalVariants = variants.Count,
                    InStockVariants = inStockCount,
                    LowStockVariants = lowStockCount,
                    OutOfStockVariants = outOfStockCount
                },
                TopSellingProducts = topProducts,
                SalesTrend = recentSalesTrend,
                OrderStatusDistribution = statusCounts
            };
        }
    }
}
