using Application.DTO.Fashion;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Fashion.Commands
{
    public record UpdateStoreSellingCategoriesCommand(int TenantId, List<int> CategoryIds) : IRequest<StoreSellingCategoriesDto>;

    public class UpdateStoreSellingCategoriesCommandHandler(IApplicationDbcontext context)
        : IRequestHandler<UpdateStoreSellingCategoriesCommand, StoreSellingCategoriesDto>
    {
        public async Task<StoreSellingCategoriesDto> Handle(UpdateStoreSellingCategoriesCommand request, CancellationToken cancellationToken)
        {
            var existing = await context.StoreCategories
                .Where(sc => sc.TenantId == request.TenantId)
                .ToListAsync(cancellationToken);

            context.StoreCategories.RemoveRange(existing);

            var validCategoryIds = await context.FashionCategories
                .Where(c => request.CategoryIds.Contains(c.CategoryId))
                .Select(c => c.CategoryId)
                .ToListAsync(cancellationToken);

            foreach (var catId in validCategoryIds)
            {
                context.StoreCategories.Add(new StoreCategory
                {
                    TenantId = request.TenantId,
                    CategoryId = catId,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await context.SaveChangesAsync(cancellationToken);

            var tenant = await context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == request.TenantId, cancellationToken);

            var updatedCats = await context.StoreCategories
                .Include(sc => sc.Category)
                .Where(sc => sc.TenantId == request.TenantId)
                .ToListAsync(cancellationToken);

            return new StoreSellingCategoriesDto
            {
                TenantId = request.TenantId,
                StoreName = tenant?.StoreName ?? string.Empty,
                StoreSlug = tenant?.Slug ?? string.Empty,
                CategoryIds = updatedCats.Select(sc => sc.CategoryId).ToList(),
                Categories = updatedCats.Where(sc => sc.Category != null).Select(sc => new FashionCategoryDto
                {
                    CategoryId = sc.Category.CategoryId,
                    CategoryName = sc.Category.CategoryName,
                    Slug = sc.Category.Slug,
                    ParentCategoryId = sc.Category.ParentCategoryId,
                    Icon = sc.Category.Icon,
                    DisplayOrder = sc.Category.DisplayOrder
                }).ToList()
            };
        }
    }
}
