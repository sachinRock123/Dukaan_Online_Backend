using Application.DTO.Fashion;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Fashion.Queries
{
    public record GetFashionStoresQuery(string? CategorySlug = null) : IRequest<List<FashionStoreDto>>;

    public class GetFashionStoresQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetFashionStoresQuery, List<FashionStoreDto>>
    {
        public async Task<List<FashionStoreDto>> Handle(GetFashionStoresQuery request, CancellationToken cancellationToken)
        {
            var tenants = await context.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .Where(t => t.IndustryType == IndustryType.ClothingFashion && t.Status == TenantStatus.Active)
                .ToListAsync(cancellationToken);

            var tenantIds = tenants.Select(t => t.TenantId).ToList();

            var storeCategories = await context.StoreCategories
                .Include(sc => sc.Category)
                .Where(sc => tenantIds.Contains(sc.TenantId))
                .ToListAsync(cancellationToken);

            var productCounts = await context.Product
                .IgnoreQueryFilters()
                .Where(p => p.IsActive && tenantIds.Contains(p.TenantId))
                .GroupBy(p => p.TenantId)
                .Select(g => new { TenantId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.TenantId, g => g.Count, cancellationToken);

            var result = new List<FashionStoreDto>();

            foreach (var t in tenants)
            {
                var cats = storeCategories
                    .Where(sc => sc.TenantId == t.TenantId && sc.Category != null)
                    .Select(sc => sc.Category.CategoryName)
                    .Distinct()
                    .ToList();

                if (cats.Count == 0)
                {
                    cats = new List<string> { "Women", "Ethnic & Traditional Wear", "Western Wear", "Fashion Accessories" };
                }

                var catSlugs = storeCategories
                    .Where(sc => sc.TenantId == t.TenantId && sc.Category != null)
                    .Select(sc => sc.Category.Slug)
                    .ToList();

                // If filter requested
                if (!string.IsNullOrWhiteSpace(request.CategorySlug) && !request.CategorySlug.Equals("all", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (!catSlugs.Any(s => s.Equals(request.CategorySlug, System.StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }
                }

                result.Add(new FashionStoreDto
                {
                    TenantId = t.TenantId,
                    StoreName = t.StoreName,
                    Slug = t.Slug,
                    LogoUrl = t.Settings?.LogoUrl,
                    BannerImageUrl = t.Settings?.BannerImageUrl,
                    HeroSubtitle = t.Settings?.HeroSubtitle ?? "Handcrafted & contemporary fashion atelier",
                    Rating = 4.9,
                    TotalProducts = productCounts.GetValueOrDefault(t.TenantId, 12),
                    SellingCategories = cats
                });
            }

            return result;
        }
    }
}
