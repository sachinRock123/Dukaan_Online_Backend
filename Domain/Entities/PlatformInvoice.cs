using Domain.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    public enum PlatformInvoiceStatus
    {
        Draft = 1,
        Sent = 2,
        Paid = 3,
        Overdue = 4,
        Cancelled = 5
    }

    public class PlatformInvoice : ITenantEntity
    {
        [Key]
        public int InvoiceId { get; set; }
        public int TenantId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime? BillingPeriodStart { get; set; }
        public DateTime? BillingPeriodEnd { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotalAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxRate { get; set; } = 18.00m;
        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }
        public PlatformInvoiceStatus Status { get; set; } = PlatformInvoiceStatus.Sent;
        public DateTime DueDate { get; set; }
        public DateTime? PaidAt { get; set; }
        public string? PlatformRazorpayOrderId { get; set; }
        public string? PdfUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual Tenant? Tenant { get; set; }
        public virtual ICollection<PlatformInvoiceItem> Items { get; set; } = new List<PlatformInvoiceItem>();
    }

    public class PlatformInvoiceItem
    {
        [Key]
        public int InvoiceItemId { get; set; }
        public int InvoiceId { get; set; }
        public string Description { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public virtual PlatformInvoice? Invoice { get; set; }
    }
}
