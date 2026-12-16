using System;
using System.Collections.Generic;

namespace Application.Features.Returns.DTOs
{
    public class ReturnResponseDto
    {
        public int ReturnRequestId { get; set; }
        public int TenantId { get; set; }
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? CustomerNotes { get; set; }
        public string? ProofImageUrl { get; set; }
        public string ReturnType { get; set; } = "Refund";
        public string Status { get; set; } = "Requested";
        public decimal RefundAmount { get; set; }
        public string? RefundTransactionId { get; set; }
        public string? ExchangeSizeRequested { get; set; }
        public string? MerchantNotes { get; set; }
        public string? AdminNotes { get; set; }
        public DateTime RequestedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public List<ReturnItemResponseDto> Items { get; set; } = [];
    }

    public class ReturnItemResponseDto
    {
        public int ReturnRequestItemId { get; set; }
        public int OrderItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int? ProductVariantId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string? ImageUrl { get; set; }
    }
}
