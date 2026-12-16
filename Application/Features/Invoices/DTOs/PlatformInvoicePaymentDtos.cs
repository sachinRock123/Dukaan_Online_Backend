using System;

namespace Application.Features.Invoices.DTOs
{
    public class PlatformInvoicePaymentInitResponseDto
    {
        public int InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public long AmountInPaise { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; } = "INR";
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayKeyId { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
    }

    public class VerifyInvoicePaymentRequestDto
    {
        public int InvoiceId { get; set; }
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string RazorpaySignature { get; set; } = string.Empty;
    }
}
