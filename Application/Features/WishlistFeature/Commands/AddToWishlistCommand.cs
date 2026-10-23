using Application.Features.WishlistFeature.DTOs;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.WishlistFeature.Commands
{
    public record AddToWishlistCommand(int CustomerId, int ProductId) : IRequest<WishlistActionResult>;

    public class AddToWishlistCommandHandler(IApplicationDbcontext dbContext) : IRequestHandler<AddToWishlistCommand, WishlistActionResult>
    {
        public async Task<WishlistActionResult> Handle(AddToWishlistCommand request, CancellationToken cancellationToken)
        {
            var productExists = await dbContext.Product
                .AnyAsync(p => p.ProductId == request.ProductId, cancellationToken);

            if (!productExists)
            {
                return new WishlistActionResult
                {
                    Success = false,
                    NotFound = true,
                    Message = "Product not found.",
                    ProductId = request.ProductId
                };
            }

            var existing = await dbContext.Wishlist
                .FirstOrDefaultAsync(w => w.CustomerId == request.CustomerId && w.ProductId == request.ProductId, cancellationToken);

            if (existing != null)
            {
                return new WishlistActionResult
                {
                    Success = true,
                    IsWishlisted = true,
                    WishlistId = existing.WishlistId,
                    ProductId = request.ProductId,
                    Message = "Item is already in your wishlist."
                };
            }

            var wishlistItem = new Wishlist
            {
                CustomerId = request.CustomerId,
                ProductId = request.ProductId
            };

            dbContext.Wishlist.Add(wishlistItem);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new WishlistActionResult
            {
                Success = true,
                IsWishlisted = true,
                WishlistId = wishlistItem.WishlistId,
                ProductId = request.ProductId,
                Message = "Item added to your wishlist."
            };
        }
    }
}
