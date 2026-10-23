using Application.Features.Reviews.DTOs;
using Domain.Entities;
using System;

namespace Application.Features.Reviews.Mappers
{
    public static class ReviewMappingExtensions
    {
        public static ReviewItemDto ToReviewItemDto(this Review r, bool isVerifiedBuyer = true, bool canDelete = true)
        {
            return new ReviewItemDto
            {
                ReviewId = r.ReviewId,
                ProductId = r.ProductId,
                CustomerId = r.CustomerId,
                CustomerName = string.IsNullOrWhiteSpace(r.Customer?.FirstName)
                    ? "Verified Customer"
                    : $"{r.Customer.FirstName} {r.Customer.LastName}".Trim(),
                Rating = r.Rating,
                Comment = r.Comment,
                ReviewDate = r.ReviewDate,
                IsVerifiedBuyer = isVerifiedBuyer,
                CanDelete = canDelete
            };
        }
    }
}
