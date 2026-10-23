namespace Application.Features.Analytics.DTOs
{
    public class LowStockItemResponse
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int ProductVariantId { get; set; }
        public string? ColorName { get; set; }
        public string? SizeName { get; set; }
        public int CurrentInventory { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public string Status { get; set; } = "Low Stock";
    }
}
