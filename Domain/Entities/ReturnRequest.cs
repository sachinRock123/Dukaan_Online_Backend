using Domain.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    public enum ReturnStatus
    {
        Requested = 1,       // Customer submitted return request
        Approved = 2,        // Merchant approved, awaiting return shipment/pickup
        InTransit = 3,       // Item picked up / dispatched back to merchant
        Received = 4,        // Merchant received returned garment
        Refunded = 5,        // Refund processed to customer (and stock restored)
        Rejected = 6,        // Merchant rejected return request
        Disputed = 7,        // Customer escalated to Admin arbitration
        DisputeResolved = 8  // Admin resolved dispute (approved refund or upheld rejection)
    }

    public enum ReturnType
    {
        Refund = 1,          // Refund payment back to customer
        Exchange = 2         // Exchange for different size/variant
    }

    public class ReturnRequest : ITenantEntity
    {
        public int ReturnRequestId { get; set; }
        public int TenantId { get; set; }
        public int OrderId { get; set; }
        public int CustomerId { get; set; }

        public string Reason { get; set; } = string.Empty;
        public string? CustomerNotes { get; set; }
        public string? ProofImageUrl { get; set; }
        public ReturnType ReturnType { get; set; } = ReturnType.Refund;
        public ReturnStatus Status { get; set; } = ReturnStatus.Requested;

        [Column(TypeName = "decimal(18,2)")]
        public decimal RefundAmount { get; set; }
        public string? RefundTransactionId { get; set; }
        public string? ExchangeSizeRequested { get; set; }

        public string? MerchantNotes { get; set; }
        public string? AdminNotes { get; set; }

        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ApprovedAt { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }

        public virtual Order? Order { get; set; }
        public virtual Customer? Customer { get; set; }
        public virtual ICollection<ReturnRequestItem> ReturnItems { get; set; } = new List<ReturnRequestItem>();
    }

    public class ReturnRequestItem
    {
        public int ReturnRequestItemId { get; set; }
        public int ReturnRequestId { get; set; }
        public int OrderItemId { get; set; }
        public int ProductId { get; set; }
        public int? ProductVariantId { get; set; }
        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        public virtual ReturnRequest? ReturnRequest { get; set; }
        public virtual OrderItem? OrderItem { get; set; }
        public virtual Product? Product { get; set; }
    }
}
