using System.Collections.Generic;

namespace Application.Features.Analytics.DTOs
{
    public class SellerAnalyticsResponse
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public decimal AverageOrderValue { get; set; }
        public InventoryHealthDto InventoryHealth { get; set; } = new();
        public List<TopProductDto> TopSellingProducts { get; set; } = [];
        public List<TrendPointDto> SalesTrend { get; set; } = [];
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
        public int RemainingStock { get; set; }
    }
}
