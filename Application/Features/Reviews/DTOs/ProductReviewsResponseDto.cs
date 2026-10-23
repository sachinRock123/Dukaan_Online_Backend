using System.Collections.Generic;

namespace Application.Features.Reviews.DTOs
{
    public class ProductReviewsResponseDto
    {
        public int ProductId { get; set; }
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public RatingDistributionDto Distribution { get; set; } = new();
        public List<ReviewItemDto> Reviews { get; set; } = [];
    }

    public class RatingDistributionDto
    {
        public int Star5 { get; set; }
        public int Star4 { get; set; }
        public int Star3 { get; set; }
        public int Star2 { get; set; }
        public int Star1 { get; set; }
    }
}
