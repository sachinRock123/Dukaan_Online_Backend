using Application.DTO.Fashion;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Fashion.Queries
{
    public class GetFashionMarketplaceProductsQuery : IRequest<FashionMarketplaceResult>
    {
        public string? CategorySlug { get; set; }
        public string? SubcategorySlug { get; set; }
        public string? StoreSlug { get; set; }
        public string? Gender { get; set; }
        public string? Size { get; set; }
        public string? Color { get; set; }
        public string? Fabric { get; set; }
        public string? Occasion { get; set; }
        public string? ActivityType { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public int? MinDiscount { get; set; }
        public double? MinRating { get; set; }
        public string? SearchTerm { get; set; }
        public string? SortBy { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 24;
    }

    public class FashionMarketplaceResult
    {
        public List<FashionMarketplaceProductDto> Products { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }

    public class GetFashionMarketplaceProductsQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetFashionMarketplaceProductsQuery, FashionMarketplaceResult>
    {
        public async Task<FashionMarketplaceResult> Handle(GetFashionMarketplaceProductsQuery request, CancellationToken cancellationToken)
        {
            // 1. Load active fashion tenants
            var fashionTenants = await context.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .Where(t => t.IndustryType == IndustryType.ClothingFashion && t.Status == TenantStatus.Active)
                .ToDictionaryAsync(t => t.TenantId, cancellationToken);

            var fashionTenantIds = fashionTenants.Keys.ToList();

            // 2. Query products across fashion tenants
            var query = context.Product
                .IgnoreQueryFilters()
                .Include(p => p.ProductVariants)
                .Where(p => p.IsActive && fashionTenantIds.Contains(p.TenantId));

            // Specific Store filter
            if (!string.IsNullOrWhiteSpace(request.StoreSlug))
            {
                var targetTenant = fashionTenants.Values.FirstOrDefault(t => t.Slug.Equals(request.StoreSlug, StringComparison.OrdinalIgnoreCase));
                if (targetTenant != null)
                {
                    query = query.Where(p => p.TenantId == targetTenant.TenantId);
                }
            }

            // Search filter
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term));
            }

            var rawProducts = await query.ToListAsync(cancellationToken);

            // Fetch fashion categories
            var fashionCats = await context.FashionCategories.ToListAsync(cancellationToken);

            // Filter in memory for rich attributes (JSON attributes, categories, subcategories)
            var mappedList = new List<FashionMarketplaceProductDto>();

            foreach (var p in rawProducts)
            {
                var tenant = fashionTenants.GetValueOrDefault(p.TenantId);
                var variant = p.ProductVariants.FirstOrDefault();

                decimal basePrice = p.BasePrice > 0 ? p.BasePrice : (variant?.Price ?? 1499m);
                decimal salePrice = (variant?.SalePrice > 0) ? variant.SalePrice : basePrice;
                int discount = basePrice > salePrice ? (int)Math.Round(((basePrice - salePrice) / basePrice) * 100) : 0;

                // Parse IndustryAttributesJson
                string? fabric = null;
                string? occasion = null;
                string? fit = null;
                string? gender = p.Gender;
                string? activityType = null;
                List<string> sizes = new();
                List<string> colors = new();

                if (!string.IsNullOrWhiteSpace(p.IndustryAttributesJson))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(p.IndustryAttributesJson);
                        var root = doc.RootElement;
                        if (root.TryGetProperty("FabricType", out var fabElem)) fabric = fabElem.GetString();
                        if (root.TryGetProperty("Occasion", out var occElem)) occasion = occElem.GetString();
                        if (root.TryGetProperty("FitType", out var fitElem)) fit = fitElem.GetString();
                        if (root.TryGetProperty("Gender", out var genElem) && string.IsNullOrEmpty(gender)) gender = genElem.GetString();
                        if (root.TryGetProperty("ActivityType", out var actElem)) activityType = actElem.GetString();

                        if (root.TryGetProperty("AvailableSizes", out var sizesElem) && sizesElem.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var s in sizesElem.EnumerateArray())
                            {
                                if (s.GetString() is string sVal) sizes.Add(sVal);
                            }
                        }

                        if (root.TryGetProperty("Colors", out var colElem) && colElem.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var c in colElem.EnumerateArray())
                            {
                                if (c.GetString() is string cVal) colors.Add(cVal);
                            }
                        }
                    }
                    catch { }
                }

                if (sizes.Count == 0) sizes = new List<string> { "S", "M", "L", "XL" };
                if (colors.Count == 0) colors = new List<string> { "Ivory", "Navy", "Gold", "Crimson" };

                // Map Category & Subcategory names
                var matchedSubcat = fashionCats.FirstOrDefault(c => c.CategoryId == p.SubcategoryId);
                var matchedCat = fashionCats.FirstOrDefault(c => c.CategoryId == p.CategoryId);

                // Derive appropriate fashion category if not explicitly set
                string catName = matchedCat?.CategoryName ?? "Women";
                string catSlug = matchedCat?.Slug ?? "women";
                string? subcatName = matchedSubcat?.CategoryName;
                string? subcatSlug = matchedSubcat?.Slug;

                var text = (p.Name + " " + p.Description).ToLower();
                if (matchedCat == null)
                {
                    if (text.Contains("saree") || text.Contains("kurti") || text.Contains("anarkali") || text.Contains("lehenga"))
                    {
                        catName = "Women";
                        catSlug = "women";
                        subcatName = text.Contains("saree") ? "Sarees" : "Kurtis & Ethnic Wear";
                        subcatSlug = text.Contains("saree") ? "women-sarees" : "women-kurtis-ethnic";
                    }
                    else if (text.Contains("shirt") || text.Contains("polo") || text.Contains("men"))
                    {
                        catName = "Men";
                        catSlug = "men";
                        subcatName = text.Contains("shirt") ? "Shirts" : "T-Shirts";
                        subcatSlug = text.Contains("shirt") ? "men-shirts" : "men-tshirts";
                    }
                    else if (text.Contains("jacket") || text.Contains("denim") || text.Contains("jeans"))
                    {
                        catName = "Western Wear";
                        catSlug = "western-wear";
                        subcatName = "Jackets & Coats";
                        subcatSlug = "western-jackets";
                    }
                    else if (text.Contains("gym") || text.Contains("run") || text.Contains("sport") || text.Contains("active"))
                    {
                        catName = "Sportswear & Activewear";
                        catSlug = "sportswear";
                        subcatName = "Running Wear";
                        subcatSlug = "sportswear-running-wear";
                    }
                }

                var item = new FashionMarketplaceProductDto
                {
                    ProductId = p.ProductId,
                    TenantId = p.TenantId,
                    StoreName = tenant?.StoreName ?? "Fashion Atelier",
                    StoreSlug = tenant?.Slug ?? "fashor-boutique",
                    StoreLogoUrl = tenant?.Settings?.LogoUrl,
                    Name = p.Name,
                    SKU = p.SKU,
                    Description = p.Description,
                    CategoryId = p.CategoryId,
                    CategoryName = catName,
                    CategorySlug = catSlug,
                    SubcategoryId = p.SubcategoryId,
                    SubcategoryName = subcatName,
                    SubcategorySlug = subcatSlug,
                    Gender = gender ?? (catSlug == "men" ? "Men" : "Women"),
                    BasePrice = basePrice,
                    SalePrice = salePrice,
                    DiscountPercentage = discount,
                    Rating = 4.8,
                    ReviewCount = 28,
                    Images = variant?.Image ?? new List<string> { "https://images.unsplash.com/photo-1583391733956-3750e0ff4e8b?auto=format&fit=crop&w=600&q=80" },
                    Sizes = sizes,
                    Colors = colors,
                    Fabric = fabric,
                    Occasion = occasion,
                    Fit = fit,
                    ActivityType = activityType,
                    InStock = (variant?.Inventory ?? 10) > 0
                };

                mappedList.Add(item);
            }

            // Apply category and dynamic in-memory filters
            var filtered = mappedList.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(request.CategorySlug) && !request.CategorySlug.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(p =>
                    p.CategorySlug.Equals(request.CategorySlug, StringComparison.OrdinalIgnoreCase) ||
                    (request.CategorySlug.Equals("ethnic-wear", StringComparison.OrdinalIgnoreCase) && (p.CategorySlug == "women" && (p.SubcategorySlug?.Contains("ethnic") == true || p.SubcategorySlug?.Contains("saree") == true))));
            }

            if (!string.IsNullOrWhiteSpace(request.SubcategorySlug))
            {
                filtered = filtered.Where(p => p.SubcategorySlug != null && p.SubcategorySlug.Equals(request.SubcategorySlug, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(request.Gender))
            {
                filtered = filtered.Where(p => p.Gender != null && p.Gender.Equals(request.Gender, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(request.Size))
            {
                filtered = filtered.Where(p => p.Sizes.Any(s => s.Equals(request.Size, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(request.Color))
            {
                filtered = filtered.Where(p => p.Colors.Any(c => c.Contains(request.Color, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(request.Fabric))
            {
                filtered = filtered.Where(p => p.Fabric != null && p.Fabric.Contains(request.Fabric, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(request.Occasion))
            {
                filtered = filtered.Where(p => p.Occasion != null && p.Occasion.Contains(request.Occasion, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(request.ActivityType))
            {
                filtered = filtered.Where(p => p.ActivityType != null && p.ActivityType.Contains(request.ActivityType, StringComparison.OrdinalIgnoreCase));
            }

            if (request.MinPrice.HasValue)
            {
                filtered = filtered.Where(p => p.SalePrice >= request.MinPrice.Value);
            }

            if (request.MaxPrice.HasValue)
            {
                filtered = filtered.Where(p => p.SalePrice <= request.MaxPrice.Value);
            }

            if (request.MinDiscount.HasValue && request.MinDiscount.Value > 0)
            {
                filtered = filtered.Where(p => p.DiscountPercentage >= request.MinDiscount.Value);
            }

            // Sorting
            filtered = request.SortBy switch
            {
                "price-low" => filtered.OrderBy(p => p.SalePrice),
                "price-high" => filtered.OrderByDescending(p => p.SalePrice),
                "discount" => filtered.OrderByDescending(p => p.DiscountPercentage),
                "rating" => filtered.OrderByDescending(p => p.Rating),
                _ => filtered.OrderByDescending(p => p.ProductId)
            };

            var list = filtered.ToList();
            var totalCount = list.Count;
            var pageSize = request.PageSize < 1 ? 24 : request.PageSize;
            var pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
            var pagedItems = list.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

            return new FashionMarketplaceResult
            {
                Products = pagedItems,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };
        }
    }
}
