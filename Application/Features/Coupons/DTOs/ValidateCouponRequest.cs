namespace Application.Features.Coupons.DTOs
{
    public class ValidateCouponRequest
    {
        public string Code { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
    }

    public class ValidateCouponResponse
    {
        public int CouponId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal NewSubtotal { get; set; }
    }
}
