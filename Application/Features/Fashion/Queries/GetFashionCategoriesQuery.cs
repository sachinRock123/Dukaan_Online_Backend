using Application.DTO.Fashion;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Fashion.Queries
{
    public record GetFashionCategoriesQuery : IRequest<List<FashionCategoryDto>>;

    public class GetFashionCategoriesQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetFashionCategoriesQuery, List<FashionCategoryDto>>
    {
        public async Task<List<FashionCategoryDto>> Handle(GetFashionCategoriesQuery request, CancellationToken cancellationToken)
        {
            var allCategories = await context.FashionCategories
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync(cancellationToken);

            var topLevel = allCategories
                .Where(c => c.ParentCategoryId == null)
                .Select(c => new FashionCategoryDto
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName,
                    Slug = c.Slug,
                    ParentCategoryId = null,
                    Icon = c.Icon,
                    ImageUrl = c.ImageUrl,
                    Description = c.Description,
                    DisplayOrder = c.DisplayOrder,
                    Subcategories = allCategories
                        .Where(sub => sub.ParentCategoryId == c.CategoryId)
                        .OrderBy(sub => sub.DisplayOrder)
                        .Select(sub => new FashionCategoryDto
                        {
                            CategoryId = sub.CategoryId,
                            CategoryName = sub.CategoryName,
                            Slug = sub.Slug,
                            ParentCategoryId = sub.ParentCategoryId,
                            Icon = sub.Icon,
                            ImageUrl = sub.ImageUrl,
                            Description = sub.Description,
                            DisplayOrder = sub.DisplayOrder
                        })
                        .ToList()
                })
                .ToList();

            return topLevel;
        }
    }
}
