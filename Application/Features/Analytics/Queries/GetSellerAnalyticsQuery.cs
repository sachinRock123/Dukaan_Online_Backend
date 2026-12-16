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
    public record GetSellerAnalyticsQuery(string? TimeRange = null, DateTime? StartDate = null, DateTime? EndDate = null) : IRequest<SellerAnalyticsResponse>;

    public class GetSellerAnalyticsQueryHandler(IApplicationDbcontext dbContext) : IRequestHandler<GetSellerAnalyticsQuery, SellerAnalyticsResponse>
    {
        public async Task<SellerAnalyticsResponse> Handle(GetSellerAnalyticsQuery request, CancellationToken cancellationToken)
        {
            // 1. Fetch Orders (Scoped to current store tenant via tenant query filters)
            var allOrders = await dbContext.Order
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.ProductVariants)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.ProductVariant)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync(cancellationToken);

            var today = DateTime.UtcNow.Date;

            // Apply Time Range Filtering
            var orders = allOrders.AsQueryable();

            if (request.StartDate.HasValue && request.EndDate.HasValue)
            {
                var start = request.StartDate.Value.Date;
                var end = request.EndDate.Value.Date.AddDays(1).AddTicks(-1);
                orders = orders.Where(o => o.OrderDate >= start && o.OrderDate <= end);
            }
            else
            {
                orders = request.TimeRange?.ToLowerInvariant() switch
                {
                    "today" or "day" => orders.Where(o => o.OrderDate.Date == today),
                    "week" or "7days" => orders.Where(o => o.OrderDate >= today.AddDays(-7)),
                    "month" or "30days" => orders.Where(o => o.OrderDate >= today.AddDays(-30)),
                    "quarter" or "90days" => orders.Where(o => o.OrderDate >= today.AddDays(-90)),
                    "year" or "ytd" => orders.Where(o => o.OrderDate >= new DateTime(today.Year, 1, 1)),
                    _ => orders
                };
            }

            var filteredOrders = orders.ToList();
            var validOrders = filteredOrders
                .Where(o => !string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .ToList();

            // 2. Fetch Catalog Products & Variants
            var products = await dbContext.Product
                .Include(p => p.ProductVariants)
                    .ThenInclude(v => v.Color)
                .ToListAsync(cancellationToken);

            var variants = products.SelectMany(p => p.ProductVariants).ToList();

            // 3. Fetch Returns
            var allReturns = await dbContext.ReturnRequests
                .ToListAsync(cancellationToken);

            // Filter returns within the active period
            var returnsInPeriod = allReturns;
            if (request.StartDate.HasValue && request.EndDate.HasValue)
            {
                returnsInPeriod = allReturns.Where(r => r.RequestedAt >= request.StartDate.Value && r.RequestedAt <= request.EndDate.Value.AddDays(1)).ToList();
            }
            else if (!string.IsNullOrWhiteSpace(request.TimeRange) && !request.TimeRange.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                var periodDays = request.TimeRange.ToLowerInvariant() switch
                {
                    "today" or "day" => 1,
                    "week" or "7days" => 7,
                    "month" or "30days" => 30,
                    "quarter" or "90days" => 90,
                    "year" or "ytd" => 365,
                    _ => 0
                };
                if (periodDays > 0)
                {
                    var cutoff = today.AddDays(-periodDays);
                    returnsInPeriod = allReturns.Where(r => r.RequestedAt >= cutoff).ToList();
                }
            }

            // 4. Financial Calculations (Strictly following SRS 5.2 & Accounting Rules)
            decimal totalRevenue = validOrders.Sum(o => o.Total);
            decimal grossRevenue = totalRevenue;

            // COGS = sum(Actual Purchase Cost * Qty)
            decimal totalCogs = validOrders.Sum(o => o.TotalCostOfGoods > 0
                ? o.TotalCostOfGoods
                : o.OrderItems.Sum(i =>
                {
                    decimal unitCost = i.UnitCostPrice > 0
                        ? i.UnitCostPrice
                        : (i.ProductVariant != null && i.ProductVariant.CostPrice > 0
                            ? i.ProductVariant.CostPrice
                            : (i.Product != null && i.Product.CostPrice > 0 ? i.Product.CostPrice : 0m));
                    return unitCost * i.Quantity;
                }));

            // Gross Profit = Gross Revenue - COGS
            decimal grossProfit = totalRevenue - totalCogs;
            decimal grossProfitMargin = totalRevenue > 0 ? Math.Round((grossProfit / totalRevenue) * 100m, 2) : 0m;

            // Payment Gateway Fees (2% of gross revenue)
            decimal gatewayFees = Math.Round(totalRevenue * 0.02m, 2);

            // Returns Loss (sum of refunds for processed/approved returns)
            decimal returnsLoss = returnsInPeriod
                .Where(r => r.Status == ReturnStatus.Refunded || r.Status == ReturnStatus.Approved || r.Status == ReturnStatus.Received)
                .Sum(r => r.RefundAmount);

            // Total Shipping collected & taxes
            decimal totalShipping = validOrders.Sum(o => o.ShippingCost);
            decimal totalTaxes = validOrders.Sum(o => o.Tax);
            decimal totalDiscounts = validOrders.Sum(o => o.Discount);

            // Net Profit = Revenue - COGS - Taxes - Returns Loss
            decimal netProfit = totalRevenue - totalCogs - totalTaxes - returnsLoss;
            decimal netProfitMargin = totalRevenue > 0 ? Math.Round((netProfit / totalRevenue) * 100m, 2) : 0m;

            int totalOrdersCount = filteredOrders.Count;
            decimal aov = totalOrdersCount > 0 ? Math.Round(totalRevenue / totalOrdersCount, 2) : 0m;

            // 5. Inventory Health Metrics
            var inStockCount = variants.Count(v => v.Inventory > 5);
            var lowStockCount = variants.Count(v => v.Inventory > 0 && v.Inventory <= 5);
            var outOfStockCount = variants.Count(v => v.Inventory == 0);

            // 6. Top Selling SKUs (with units, turnover, cost, and gross margin)
            var topProducts = validOrders
                .SelectMany(o => o.OrderItems)
                .GroupBy(i => i.ProductId)
                .Select(g =>
                {
                    var prod = products.FirstOrDefault(p => p.ProductId == g.Key);
                    var primaryVariant = prod?.ProductVariants?.FirstOrDefault();
                    var unitsSold = g.Sum(i => i.Quantity);
                    var itemRevenue = g.Sum(i => i.Price * i.Quantity);
                    var itemCogs = g.Sum(i =>
                    {
                        decimal cost = i.UnitCostPrice > 0
                            ? i.UnitCostPrice
                            : (i.ProductVariant != null && i.ProductVariant.CostPrice > 0
                                ? i.ProductVariant.CostPrice
                                : (prod != null && prod.CostPrice > 0 ? prod.CostPrice : 0m));
                        return cost * i.Quantity;
                    });
                    var itemProfit = itemRevenue - itemCogs;
                    var itemMargin = itemRevenue > 0 ? Math.Round((itemProfit / itemRevenue) * 100m, 2) : 0m;

                    return new TopProductDto
                    {
                        ProductId = g.Key,
                        ProductName = prod?.Name ?? $"Product #{g.Key}",
                        ImageUrl = primaryVariant?.Image?.FirstOrDefault() ?? "/default-image.jpg",
                        UnitsSold = unitsSold,
                        Revenue = itemRevenue,
                        CostOfGoods = itemCogs,
                        GrossProfit = itemProfit,
                        GrossMarginPercentage = itemMargin,
                        RemainingStock = prod?.ProductVariants?.Sum(v => v.Inventory) ?? 0
                    };
                })
                .OrderByDescending(p => p.Revenue)
                .Take(10)
                .ToList();

            // 7. Dead Stock Analytics (Dormant inventory with >0 stock but 0 sales)
            var soldVariantIds = validOrders
                .SelectMany(o => o.OrderItems)
                .Where(i => i.ProductVariantId.HasValue)
                .Select(i => i.ProductVariantId!.Value)
                .ToHashSet();

            var soldProductIds = validOrders
                .SelectMany(o => o.OrderItems)
                .Select(i => i.ProductId)
                .ToHashSet();

            var deadStockItems = new List<DeadStockItemDto>();
            decimal totalLockedCapital = 0m;
            int totalDeadStockUnits = 0;

            foreach (var variant in variants.Where(v => v.Inventory > 0))
            {
                bool hasSold = soldVariantIds.Contains(variant.ProductVariantId) || soldProductIds.Contains(variant.ProductId);
                if (!hasSold)
                {
                    var prod = products.FirstOrDefault(p => p.ProductId == variant.ProductId);
                    var cost = variant.CostPrice > 0
                        ? variant.CostPrice
                        : (prod != null && prod.CostPrice > 0 ? prod.CostPrice : 0m);

                    var lockedVal = variant.Inventory * cost;
                    totalLockedCapital += lockedVal;
                    totalDeadStockUnits += variant.Inventory;

                    deadStockItems.Add(new DeadStockItemDto
                    {
                        ProductId = variant.ProductId,
                        ProductName = prod?.Name ?? $"Product #{variant.ProductId}",
                        VariantId = variant.ProductVariantId,
                        VariantSKU = variant.VariantSKU ?? prod?.SKU ?? $"SKU-{variant.ProductVariantId}",
                        StockQuantity = variant.Inventory,
                        UnitCostPrice = cost,
                        LockedCapital = lockedVal,
                        DaysWithoutSale = Math.Max(30, (int)(today - (prod?.ListedOn.Date ?? today.AddDays(-30))).TotalDays),
                        ImageUrl = variant.Image?.FirstOrDefault() ?? "/default-image.jpg"
                    });
                }
            }

            deadStockItems = deadStockItems
                .OrderByDescending(d => d.LockedCapital)
                .Take(15)
                .ToList();

            // 8. Return Rate Analytics
            int totalReturnRequests = returnsInPeriod.Count;
            decimal totalRefunded = returnsInPeriod
                .Where(r => r.Status == ReturnStatus.Refunded || r.Status == ReturnStatus.Approved)
                .Sum(r => r.RefundAmount);

            var returnOrdersCount = returnsInPeriod.Select(r => r.OrderId).Distinct().Count();
            decimal returnRate = totalOrdersCount > 0
                ? Math.Round(((decimal)returnOrdersCount / totalOrdersCount) * 100m, 2)
                : 0m;

            var reasonBreakdown = returnsInPeriod
                .GroupBy(r => string.IsNullOrWhiteSpace(r.Reason) ? "Other / General" : r.Reason.Trim())
                .ToDictionary(g => g.Key, g => g.Count());

            // 9. Visual Trends Across Granularities (Daily, Weekly, Monthly, Yearly)
            // A. Daily (Last 14-30 Days)
            var dailyPoints = Enumerable.Range(0, 14)
                .Select(i => today.AddDays(-i))
                .OrderBy(d => d)
                .Select(d =>
                {
                    var dayOrders = validOrders.Where(o => o.OrderDate.Date == d).ToList();
                    var dayRev = dayOrders.Sum(o => o.Subtotal > 0 ? o.Subtotal - o.Discount : o.Total);
                    var dayCogs = dayOrders.Sum(o => o.TotalCostOfGoods > 0 ? o.TotalCostOfGoods : o.OrderItems.Sum(i => i.UnitCostPrice * i.Quantity));
                    var dayGrossProfit = dayRev - dayCogs;
                    var dayNet = dayGrossProfit - (dayRev * 0.02m);

                    return new FinancialTrendPointDto
                    {
                        Label = d.ToString("dd MMM", CultureInfo.InvariantCulture),
                        GrossRevenue = dayRev,
                        COGS = dayCogs,
                        GrossProfit = dayGrossProfit,
                        NetProfit = dayNet,
                        OrderCount = dayOrders.Count
                    };
                })
                .ToList();

            // Backward compatible legacy trend
            var legacySalesTrend = dailyPoints.Select(p => new TrendPointDto
            {
                Label = p.Label,
                Amount = p.GrossRevenue,
                OrderCount = p.OrderCount
            }).ToList();

            // B. Weekly (Last 8 Weeks)
            var weeklyPoints = Enumerable.Range(0, 8)
                .Select(w =>
                {
                    var weekEnd = today.AddDays(-w * 7);
                    var weekStart = weekEnd.AddDays(-6);
                    var weekOrders = validOrders.Where(o => o.OrderDate.Date >= weekStart && o.OrderDate.Date <= weekEnd).ToList();
                    var weekRev = weekOrders.Sum(o => o.Subtotal > 0 ? o.Subtotal - o.Discount : o.Total);
                    var weekCogs = weekOrders.Sum(o => o.TotalCostOfGoods > 0 ? o.TotalCostOfGoods : o.OrderItems.Sum(i => i.UnitCostPrice * i.Quantity));
                    var weekProfit = weekRev - weekCogs;

                    return new FinancialTrendPointDto
                    {
                        Label = $"Wk {ISOWeek.GetWeekOfYear(weekEnd)}",
                        GrossRevenue = weekRev,
                        COGS = weekCogs,
                        GrossProfit = weekProfit,
                        NetProfit = weekProfit - (weekRev * 0.02m),
                        OrderCount = weekOrders.Count
                    };
                })
                .Reverse()
                .ToList();

            // C. Monthly (Last 6 Months)
            var monthlyPoints = Enumerable.Range(0, 6)
                .Select(m =>
                {
                    var date = today.AddMonths(-m);
                    var monthStart = new DateTime(date.Year, date.Month, 1);
                    var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                    var mOrders = validOrders.Where(o => o.OrderDate.Date >= monthStart && o.OrderDate.Date <= monthEnd).ToList();
                    var mRev = mOrders.Sum(o => o.Subtotal > 0 ? o.Subtotal - o.Discount : o.Total);
                    var mCogs = mOrders.Sum(o => o.TotalCostOfGoods > 0 ? o.TotalCostOfGoods : o.OrderItems.Sum(i => i.UnitCostPrice * i.Quantity));
                    var mProfit = mRev - mCogs;

                    return new FinancialTrendPointDto
                    {
                        Label = monthStart.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                        GrossRevenue = mRev,
                        COGS = mCogs,
                        GrossProfit = mProfit,
                        NetProfit = mProfit - (mRev * 0.02m),
                        OrderCount = mOrders.Count
                    };
                })
                .Reverse()
                .ToList();

            // D. Yearly (Last 3 Years)
            var yearlyPoints = Enumerable.Range(0, 3)
                .Select(y =>
                {
                    var year = today.Year - y;
                    var yStart = new DateTime(year, 1, 1);
                    var yEnd = new DateTime(year, 12, 31);
                    var yOrders = validOrders.Where(o => o.OrderDate.Date >= yStart && o.OrderDate.Date <= yEnd).ToList();
                    var yRev = yOrders.Sum(o => o.Subtotal > 0 ? o.Subtotal - o.Discount : o.Total);
                    var yCogs = yOrders.Sum(o => o.TotalCostOfGoods > 0 ? o.TotalCostOfGoods : o.OrderItems.Sum(i => i.UnitCostPrice * i.Quantity));
                    var yProfit = yRev - yCogs;

                    return new FinancialTrendPointDto
                    {
                        Label = year.ToString(),
                        GrossRevenue = yRev,
                        COGS = yCogs,
                        GrossProfit = yProfit,
                        NetProfit = yProfit - (yRev * 0.02m),
                        OrderCount = yOrders.Count
                    };
                })
                .Reverse()
                .ToList();

            // 10. Order Status Distribution
            var statusCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Paid"] = filteredOrders.Count(o => string.Equals(o.Status, "Paid", StringComparison.OrdinalIgnoreCase)),
                ["Processing"] = filteredOrders.Count(o => string.Equals(o.Status, "Processing", StringComparison.OrdinalIgnoreCase)),
                ["Dispatched"] = filteredOrders.Count(o => string.Equals(o.Status, "Dispatched", StringComparison.OrdinalIgnoreCase) || string.Equals(o.Status, "In Transit", StringComparison.OrdinalIgnoreCase)),
                ["Delivered"] = filteredOrders.Count(o => string.Equals(o.Status, "Delivered", StringComparison.OrdinalIgnoreCase)),
                ["Cancelled"] = filteredOrders.Count(o => string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            };

            return new SellerAnalyticsResponse
            {
                TotalRevenue = grossRevenue,
                GrossRevenue = grossRevenue,
                TotalCostOfGoods = totalCogs,
                COGS = totalCogs,
                GrossProfit = grossProfit,
                GrossProfitMarginPercentage = grossProfitMargin,
                PaymentGatewayFees = gatewayFees,
                ReturnsLoss = returnsLoss,
                TotalShippingCollected = totalShipping,
                NetProfit = netProfit,
                ProfitMarginPercentage = netProfitMargin,
                NetProfitMarginPercentage = netProfitMargin,
                TotalDiscounts = totalDiscounts,
                TotalTaxes = totalTaxes,
                TotalOrders = totalOrdersCount,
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
                DeadStock = new DeadStockSummaryDto
                {
                    TotalLockedCapital = totalLockedCapital,
                    TotalDeadStockUnits = totalDeadStockUnits,
                    DeadStockItems = deadStockItems
                },
                ReturnRateAnalytics = new ReturnRateAnalyticsDto
                {
                    TotalReturnRequests = totalReturnRequests,
                    TotalRefundedAmount = totalRefunded,
                    ReturnRatePercentage = returnRate,
                    ReasonBreakdown = reasonBreakdown
                },
                SalesTrend = legacySalesTrend,
                GranularTrends = new FinancialTrendGranularitiesDto
                {
                    Daily = dailyPoints,
                    Weekly = weeklyPoints,
                    Monthly = monthlyPoints,
                    Yearly = yearlyPoints
                },
                OrderStatusDistribution = statusCounts
            };
        }
    }
}
