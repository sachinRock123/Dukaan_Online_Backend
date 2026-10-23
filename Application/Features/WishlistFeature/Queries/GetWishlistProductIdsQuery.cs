using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.WishlistFeature.Queries
{
    public record GetWishlistProductIdsQuery(int CustomerId) : IRequest<List<int>>;

    public class GetWishlistProductIdsQueryHandler(IApplicationDbcontext dbContext) : IRequestHandler<GetWishlistProductIdsQuery, List<int>>
    {
        public async Task<List<int>> Handle(GetWishlistProductIdsQuery request, CancellationToken cancellationToken)
        {
            return await dbContext.Wishlist
                .Where(w => w.CustomerId == request.CustomerId)
                .Select(w => w.ProductId)
                .ToListAsync(cancellationToken);
        }
    }
}
