using Application.Features.Analytics.DTOs;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Analytics.Queries
{
    public record GetLowStockItemsQuery : IRequest<List<LowStockItemResponse>>;

    public class GetLowStockItemsQueryHandler(IApplicationDbcontext dbContext) : IRequestHandler<GetLowStockItemsQuery, List<LowStockItemResponse>>
    {
        public async Task<List<LowStockItemResponse>> Handle(GetLowStockItemsQuery request, CancellationToken cancellationToken)
        {
            var sizes = await dbContext.Sizes.ToDictionaryAsync(s => s.SizeId, s => s.SizeName, cancellationToken);

            var lowStockVariants = await dbContext.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Color)
                .Include(v => v.ProductVariantSizes)
                .Where(v => v.Inventory <= 5)
                .OrderBy(v => v.Inventory)
                .ToListAsync(cancellationToken);

            return lowStockVariants.Select(v =>
            {
                var sizeId = v.ProductVariantSizes?.FirstOrDefault()?.SizeId ?? 0;
                sizes.TryGetValue(sizeId, out var sizeName);

                return new LowStockItemResponse
                {
                    ProductId = v.ProductId,
                    ProductName = v.Product?.Name ?? $"Product #{v.ProductId}",
                    ProductVariantId = v.ProductVariantId,
                    ColorName = v.Color?.ColorName,
                    SizeName = sizeName ?? (sizeId > 0 ? sizeId.ToString() : null),
                    CurrentInventory = v.Inventory,
                    Price = v.SalePrice > 0 ? v.SalePrice : v.Price,
                    ImageUrl = v.Image?.FirstOrDefault(),
                    Status = v.Inventory == 0 ? "Out of Stock" : "Low Stock"
                };
            }).ToList();
        }
    }
}
