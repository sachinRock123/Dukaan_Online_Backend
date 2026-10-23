using Application.Features.WishlistFeature.DTOs;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.WishlistFeature.Commands
{
    public record RemoveFromWishlistCommand(int CustomerId, int ProductId) : IRequest<WishlistActionResult>;

    public class RemoveFromWishlistCommandHandler(IApplicationDbcontext dbContext) : IRequestHandler<RemoveFromWishlistCommand, WishlistActionResult>
    {
        public async Task<WishlistActionResult> Handle(RemoveFromWishlistCommand request, CancellationToken cancellationToken)
        {
            var existing = await dbContext.Wishlist
                .FirstOrDefaultAsync(w => w.CustomerId == request.CustomerId && w.ProductId == request.ProductId, cancellationToken);

            if (existing == null)
            {
                return new WishlistActionResult
                {
                    Success = false,
                    NotFound = true,
                    Message = "Item is not in your wishlist.",
                    ProductId = request.ProductId
                };
            }

            dbContext.Wishlist.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new WishlistActionResult
            {
                Success = true,
                IsWishlisted = false,
                ProductId = request.ProductId,
                Message = "Item removed from your wishlist."
            };
        }
    }
}
