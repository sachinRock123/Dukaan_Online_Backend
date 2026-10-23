using System;

namespace Application.DTO.Payment
{
    public class RazorpayRefundResponseDTO
    {
        public bool Success { get; set; }
        public string? RefundId { get; set; }
        public string? PaymentId { get; set; }
        public decimal Amount { get; set; }
        public string? Currency { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Note { get; set; }
        public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
