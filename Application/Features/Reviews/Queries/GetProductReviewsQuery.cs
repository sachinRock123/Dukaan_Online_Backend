using Application.Features.Reviews.DTOs;
using Application.Features.Reviews.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reviews.Queries
{
    public record GetProductReviewsQuery(int ProductId, int? CurrentCustomerId, bool IsStaff) : IRequest<ProductReviewsResponseDto?>;

    public class GetProductReviewsQueryHandler(IApplicationDbcontext dbContext) : IRequestHandler<GetProductReviewsQuery, ProductReviewsResponseDto?>
    {
        public async Task<ProductReviewsResponseDto?> Handle(GetProductReviewsQuery request, CancellationToken cancellationToken)
        {
            var productExists = await dbContext.Product
                .AnyAsync(p => p.ProductId == request.ProductId, cancellationToken);

            if (!productExists)
            {
                return null;
            }

            var reviews = await dbContext.Review
                .Where(r => r.ProductId == request.ProductId)
                .Include(r => r.Customer)
                .OrderByDescending(r => r.ReviewDate)
                .ToListAsync(cancellationToken);

            // Find all customers who have actually purchased this product in a paid order
            var verifiedBuyerCustomerIds = await dbContext.Order
                .Where(o => o.OrderItems.Any(item => item.ProductId == request.ProductId))
                .Select(o => o.CustomerId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var totalReviews = reviews.Count;
            var averageRating = totalReviews > 0
                ? Math.Round(reviews.Average(r => (double)r.Rating), 1)
                : 0.0;

            var distribution = new RatingDistributionDto
            {
                Star5 = reviews.Count(r => r.Rating == 5),
                Star4 = reviews.Count(r => r.Rating == 4),
                Star3 = reviews.Count(r => r.Rating == 3),
                Star2 = reviews.Count(r => r.Rating == 2),
                Star1 = reviews.Count(r => r.Rating == 1)
            };

            var reviewDtos = reviews.Select(r =>
            {
                var isVerifiedBuyer = verifiedBuyerCustomerIds.Contains(r.CustomerId);
                var canDelete = request.IsStaff || (request.CurrentCustomerId.HasValue && request.CurrentCustomerId.Value == r.CustomerId);
                return r.ToReviewItemDto(isVerifiedBuyer, canDelete);
            }).ToList();

            return new ProductReviewsResponseDto
            {
                ProductId = request.ProductId,
                AverageRating = averageRating,
                TotalReviews = totalReviews,
                Distribution = distribution,
                Reviews = reviewDtos
            };
        }
    }
}
