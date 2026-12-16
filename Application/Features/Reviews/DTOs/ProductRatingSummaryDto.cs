namespace Application.Features.Reviews.DTOs
{
    public class ProductRatingSummaryDto
    {
        public int ProductId { get; set; }
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
    }
}
