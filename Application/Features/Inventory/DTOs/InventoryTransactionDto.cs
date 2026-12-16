using Domain.Entities;
using System;

namespace Application.Features.Inventory.DTOs
{
    public class InventoryTransactionDto
    {
        public long TransactionId { get; set; }
        public int TenantId { get; set; }
        public int ProductVariantId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string SKU { get; set; } = string.Empty;
        public string? Size { get; set; }
        public string? Color { get; set; }
        public InventoryTransactionType TransactionType { get; set; }
        public string TransactionTypeName => TransactionType.ToString();
        public int QuantityDelta { get; set; }
        public int ResultingStock { get; set; }
        public decimal? UnitCostPrice { get; set; }
        public string? ReferenceNumber { get; set; }
        public string? Notes { get; set; }
        public int? RecordedByUserId { get; set; }
        public string? RecordedByUserName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class RecordInventoryAdjustmentRequest
    {
        public int ProductVariantId { get; set; }
        public InventoryTransactionType TransactionType { get; set; } = InventoryTransactionType.StockIn;
        public int QuantityDelta { get; set; }
        public decimal? UnitCostPrice { get; set; }
        public string? ReferenceNumber { get; set; }
        public string? Notes { get; set; }
    }

    public class InventoryLedgerResponse
    {
        public System.Collections.Generic.List<InventoryTransactionDto> Transactions { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
    }
}
