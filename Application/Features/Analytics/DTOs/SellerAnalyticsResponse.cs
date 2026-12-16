using System;
using System.Collections.Generic;

namespace Application.Features.Analytics.DTOs
{
    public class SellerAnalyticsResponse
    {
        // Gross Turnover & Revenue
        public decimal TotalRevenue { get; set; }
        public decimal GrossRevenue { get; set; }

        // Cost of Goods Sold (COGS)
        public decimal TotalCostOfGoods { get; set; }
        public decimal COGS { get; set; }

        // Profitability Metrics
        public decimal GrossProfit { get; set; }
        public decimal GrossProfitMarginPercentage { get; set; }
        public decimal PaymentGatewayFees { get; set; }
        public decimal ReturnsLoss { get; set; }
        public decimal TotalShippingCollected { get; set; }
        public decimal NetProfit { get; set; }
        public decimal ProfitMarginPercentage { get; set; }
        public decimal NetProfitMarginPercentage { get; set; }

        // Order Volumes & AOV
        public decimal TotalDiscounts { get; set; }
        public decimal TotalTaxes { get; set; }
        public int TotalOrders { get; set; }
        public decimal AverageOrderValue { get; set; }

        // Inventory & Product Intelligence
        public InventoryHealthDto InventoryHealth { get; set; } = new();
        public List<TopProductDto> TopSellingProducts { get; set; } = [];
        public DeadStockSummaryDto DeadStock { get; set; } = new();
        public ReturnRateAnalyticsDto ReturnRateAnalytics { get; set; } = new();

        // Visual Trend Series
        public List<TrendPointDto> SalesTrend { get; set; } = [];
        public FinancialTrendGranularitiesDto GranularTrends { get; set; } = new();
        public Dictionary<string, int> OrderStatusDistribution { get; set; } = [];
    }

    public class InventoryHealthDto
    {
        public int TotalProducts { get; set; }
        public int TotalVariants { get; set; }
        public int InStockVariants { get; set; }
        public int LowStockVariants { get; set; }
        public int OutOfStockVariants { get; set; }
    }

    public class TopProductDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public int UnitsSold { get; set; }
        public decimal Revenue { get; set; }
        public decimal CostOfGoods { get; set; }
        public decimal GrossProfit { get; set; }
        public decimal GrossMarginPercentage { get; set; }
        public int RemainingStock { get; set; }
    }

    public class DeadStockSummaryDto
    {
        public decimal TotalLockedCapital { get; set; }
        public int TotalDeadStockUnits { get; set; }
        public List<DeadStockItemDto> DeadStockItems { get; set; } = [];
    }

    public class DeadStockItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int VariantId { get; set; }
        public string VariantSKU { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public decimal UnitCostPrice { get; set; }
        public decimal LockedCapital { get; set; }
        public int DaysWithoutSale { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
    }

    public class ReturnRateAnalyticsDto
    {
        public int TotalReturnRequests { get; set; }
        public decimal TotalRefundedAmount { get; set; }
        public decimal ReturnRatePercentage { get; set; }
        public Dictionary<string, int> ReasonBreakdown { get; set; } = [];
    }

    public class FinancialTrendGranularitiesDto
    {
        public List<FinancialTrendPointDto> Daily { get; set; } = [];
        public List<FinancialTrendPointDto> Weekly { get; set; } = [];
        public List<FinancialTrendPointDto> Monthly { get; set; } = [];
        public List<FinancialTrendPointDto> Yearly { get; set; } = [];
    }

    public class FinancialTrendPointDto
    {
        public string Label { get; set; } = string.Empty;
        public decimal GrossRevenue { get; set; }
        public decimal COGS { get; set; }
        public decimal GrossProfit { get; set; }
        public decimal NetProfit { get; set; }
        public int OrderCount { get; set; }
    }
}
