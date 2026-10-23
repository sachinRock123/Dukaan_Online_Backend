namespace Application.Features.WishlistFeature.DTOs
{
    public class WishlistItemResponse
    {
        public int WishlistId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductDescription { get; set; }
        public string? BrandName { get; set; }
        public string? CategoryName { get; set; }
        public decimal Price { get; set; }
        public decimal? SalePrice { get; set; }
        public string? ImageUrl { get; set; }
        public int Inventory { get; set; }
        public bool InStock { get; set; }
    }

    public class WishlistActionResult
    {
        public bool Success { get; set; } = true;
        public bool IsWishlisted { get; set; }
        public int? WishlistId { get; set; }
        public int ProductId { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool NotFound { get; set; }
    }
}
