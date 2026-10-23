using Application.Features.Reviews.DTOs;
using Application.Features.Reviews.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reviews.Commands
{
    public class CreateReviewResult
    {
        public bool ProductNotFound { get; set; }
        public bool IsUpdated { get; set; }
        public ReviewItemDto Review { get; set; } = null!;
    }

    public record CreateReviewCommand(int CustomerId, int ProductId, int Rating, string Comment) : IRequest<CreateReviewResult>;

    public class CreateReviewCommandHandler(IApplicationDbcontext dbContext) : IRequestHandler<CreateReviewCommand, CreateReviewResult>
    {
        public async Task<CreateReviewResult> Handle(CreateReviewCommand request, CancellationToken cancellationToken)
        {
            var product = await dbContext.Product
                .FirstOrDefaultAsync(p => p.ProductId == request.ProductId, cancellationToken);

            if (product == null)
            {
                return new CreateReviewResult { ProductNotFound = true };
            }

            // Check if customer already submitted a review for this product
            var existingReview = await dbContext.Review
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.ProductId == request.ProductId && r.CustomerId == request.CustomerId, cancellationToken);

            if (existingReview != null)
            {
                existingReview.Rating = request.Rating;
                existingReview.Comment = request.Comment.Trim();
                existingReview.ReviewDate = DateTime.UtcNow;

                await dbContext.SaveChangesAsync(cancellationToken);
                return new CreateReviewResult
                {
                    IsUpdated = true,
                    Review = existingReview.ToReviewItemDto(isVerifiedBuyer: true, canDelete: true)
                };
            }

            var customer = await dbContext.Customer
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);

            var review = new Review
            {
                CustomerId = request.CustomerId,
                Customer = customer,
                ProductId = request.ProductId,
                Rating = request.Rating,
                Comment = request.Comment.Trim(),
                ReviewDate = DateTime.UtcNow
            };

            dbContext.Review.Add(review);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new CreateReviewResult
            {
                IsUpdated = false,
                Review = review.ToReviewItemDto(isVerifiedBuyer: true, canDelete: true)
            };
        }
    }
}
