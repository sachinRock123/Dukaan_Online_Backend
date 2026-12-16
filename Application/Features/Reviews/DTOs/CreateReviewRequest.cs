using System.ComponentModel.DataAnnotations;

namespace Application.Features.Reviews.DTOs
{
    public class CreateReviewRequest
    {
        [Required]
        public int ProductId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Comment { get; set; } = string.Empty;
    }
}
