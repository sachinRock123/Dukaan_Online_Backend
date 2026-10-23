using System;

namespace Application.Features.Coupons.DTOs
{
    public class CouponDto
    {
        public int CouponId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
        public decimal MinOrderAmount { get; set; }
        public decimal? MaxDiscountAmount { get; set; }
        public DateTime ValidUntil { get; set; }
        public int TimesUsed { get; set; }
        public int? UsageLimit { get; set; }
    }
}
