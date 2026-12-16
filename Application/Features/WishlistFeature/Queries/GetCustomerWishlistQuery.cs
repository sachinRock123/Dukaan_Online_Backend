using Application.Features.WishlistFeature.DTOs;
using Application.Features.WishlistFeature.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.WishlistFeature.Queries
{
    public record GetCustomerWishlistQuery(int CustomerId) : IRequest<List<WishlistItemResponse>>;

    public class GetCustomerWishlistQueryHandler(IApplicationDbcontext dbContext) : IRequestHandler<GetCustomerWishlistQuery, List<WishlistItemResponse>>
    {
        public async Task<List<WishlistItemResponse>> Handle(GetCustomerWishlistQuery request, CancellationToken cancellationToken)
        {
            var items = await dbContext.Wishlist
                .Where(w => w.CustomerId == request.CustomerId)
                .Include(w => w.Product)
                    .ThenInclude(p => p.ProductVariants)
                        .ThenInclude(v => v.Color)
                .Include(w => w.Product)
                    .ThenInclude(p => p.ProductVariants)
                        .ThenInclude(v => v.ProductVariantSizes)
                .Include(w => w.Product)
                    .ThenInclude(p => p.Category)
                .Include(w => w.Product)
                    .ThenInclude(p => p.Brand)
                .OrderByDescending(w => w.WishlistId)
                .ToListAsync(cancellationToken);

            return items.Select(w => w.ToWishlistItemDto()).ToList();
        }
    }
}
