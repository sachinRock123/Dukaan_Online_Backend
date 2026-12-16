using System;
using System.Collections.Generic;

namespace Application.Features.Invoices.DTOs
{
    public class CreatePlatformInvoiceItemRequest
    {
        public string Description { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
    }

    public class CreatePlatformInvoiceRequest
    {
        public int TenantId { get; set; }
        public string? InvoiceNumber { get; set; }
        public DateTime? BillingPeriodStart { get; set; }
        public DateTime? BillingPeriodEnd { get; set; }
        public DateTime DueDate { get; set; }
        public List<CreatePlatformInvoiceItemRequest> Items { get; set; } = new();
    }
}
