using System.Collections.Generic;

namespace Application.Features.Analytics.DTOs
{
    public class PlatformAnalyticsResponse
    {
        public decimal GrossMerchandiseValue { get; set; }
        public decimal PlatformRevenue { get; set; }
        public decimal PlatformTakeRatePercentage { get; set; }
        public int TotalOrders { get; set; }
        public int CompletedOrders { get; set; }
        public int CancelledOrders { get; set; }
        public int TotalStores { get; set; }
        public int ActiveStores { get; set; }
        public int TotalProducts { get; set; }
        public int TotalStockUnits { get; set; }
        public List<TenantPerformanceDto> TenantLeaderboard { get; set; } = [];
        public List<TrendPointDto> MonthlyTrend { get; set; } = [];
        public Dictionary<string, int> OrderStatusDistribution { get; set; } = [];
    }

    public class TenantPerformanceDto
    {
        public int TenantId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal GrossMerchandiseValue { get; set; }
        public int ActiveProducts { get; set; }
    }

    public class TrendPointDto
    {
        public string Label { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal Amount { get; set; }
    }
}
