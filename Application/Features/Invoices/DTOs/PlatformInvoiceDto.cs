using Domain.Entities;
using System;
using System.Collections.Generic;

namespace Application.Features.Invoices.DTOs
{
    public class PlatformInvoiceItemDto
    {
        public int InvoiceItemId { get; set; }
        public int InvoiceId { get; set; }
        public string Description { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Amount { get; set; }
    }

    public class PlatformInvoiceDto
    {
        public int InvoiceId { get; set; }
        public int TenantId { get; set; }
        public string TenantName { get; set; } = string.Empty;
        public string TenantSlug { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime? BillingPeriodStart { get; set; }
        public DateTime? BillingPeriodEnd { get; set; }
        public decimal SubTotalAmount { get; set; }
        public decimal TaxRate { get; set; } = 18.00m;
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public DateTime? PaidAt { get; set; }
        public string? PlatformRazorpayOrderId { get; set; }
        public string? PdfUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<PlatformInvoiceItemDto> Items { get; set; } = new();
    }
}
