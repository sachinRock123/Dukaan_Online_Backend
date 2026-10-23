using System;

namespace Application.Features.Reviews.DTOs
{
    public class ReviewItemDto
    {
        public int ReviewId { get; set; }
        public int ProductId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime ReviewDate { get; set; }
        public bool IsVerifiedBuyer { get; set; }
        public bool CanDelete { get; set; }
    }
}
