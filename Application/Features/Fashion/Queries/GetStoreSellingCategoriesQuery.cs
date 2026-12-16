using Application.DTO.Fashion;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Fashion.Queries
{
    public record GetStoreSellingCategoriesQuery(int TenantId) : IRequest<StoreSellingCategoriesDto>;

    public class GetStoreSellingCategoriesQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetStoreSellingCategoriesQuery, StoreSellingCategoriesDto>
    {
        public async Task<StoreSellingCategoriesDto> Handle(GetStoreSellingCategoriesQuery request, CancellationToken cancellationToken)
        {
            var tenant = await context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == request.TenantId, cancellationToken);

            var storeCats = await context.StoreCategories
                .Include(sc => sc.Category)
                .Where(sc => sc.TenantId == request.TenantId)
                .ToListAsync(cancellationToken);

            var catDtos = storeCats
                .Where(sc => sc.Category != null)
                .Select(sc => new FashionCategoryDto
                {
                    CategoryId = sc.Category.CategoryId,
                    CategoryName = sc.Category.CategoryName,
                    Slug = sc.Category.Slug,
                    ParentCategoryId = sc.Category.ParentCategoryId,
                    Icon = sc.Category.Icon,
                    DisplayOrder = sc.Category.DisplayOrder
                })
                .ToList();

            return new StoreSellingCategoriesDto
            {
                TenantId = request.TenantId,
                StoreName = tenant?.StoreName ?? string.Empty,
                StoreSlug = tenant?.Slug ?? string.Empty,
                CategoryIds = storeCats.Select(sc => sc.CategoryId).ToList(),
                Categories = catDtos
            };
        }
    }
}
