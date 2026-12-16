using System;
using System.Collections.Generic;

namespace Application.DTO.Fashion
{
    public class FashionCategoryDto
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public int? ParentCategoryId { get; set; }
        public string? Icon { get; set; }
        public string? ImageUrl { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public List<FashionCategoryDto> Subcategories { get; set; } = new();
    }

    public class FashionStoreDto
    {
        public int TenantId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? LogoUrl { get; set; }
        public string? BannerImageUrl { get; set; }
        public string? HeroSubtitle { get; set; }
        public double Rating { get; set; } = 4.8;
        public int TotalProducts { get; set; }
        public List<string> SellingCategories { get; set; } = new();
    }

    public class FashionMarketplaceProductDto
    {
        public int ProductId { get; set; }
        public int TenantId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public string StoreSlug { get; set; } = string.Empty;
        public string? StoreLogoUrl { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SKU { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string CategorySlug { get; set; } = string.Empty;
        public int? SubcategoryId { get; set; }
        public string? SubcategoryName { get; set; }
        public string? SubcategorySlug { get; set; }
        public string? Gender { get; set; }
        public decimal BasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public int DiscountPercentage { get; set; }
        public double Rating { get; set; } = 4.7;
        public int ReviewCount { get; set; } = 34;
        public List<string> Images { get; set; } = new();
        public List<string> Sizes { get; set; } = new();
        public List<string> Colors { get; set; } = new();
        public string? Fabric { get; set; }
        public string? Occasion { get; set; }
        public string? Fit { get; set; }
        public string? ActivityType { get; set; }
        public bool InStock { get; set; } = true;
    }

    public class StoreSellingCategoriesDto
    {
        public int TenantId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public string StoreSlug { get; set; } = string.Empty;
        public List<int> CategoryIds { get; set; } = new();
        public List<FashionCategoryDto> Categories { get; set; } = new();
    }

    public class UpdateStoreSellingCategoriesDto
    {
        public List<int> CategoryIds { get; set; } = new();
    }
}
