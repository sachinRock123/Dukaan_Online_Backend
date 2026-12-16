using System;
using System.ComponentModel.DataAnnotations;

namespace Application.Features.Coupons.DTOs
{
    public class CreateCouponRequest
    {
        [Required]
        public string Code { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DiscountType { get; set; } = 1; // 1: Percentage, 2: Fixed
        [Range(0.01, 100000)]
        public decimal DiscountValue { get; set; }
        public decimal MinOrderAmount { get; set; } = 0;
        public decimal? MaxDiscountAmount { get; set; }
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidUntil { get; set; }
        public int? UsageLimit { get; set; }
    }
}
