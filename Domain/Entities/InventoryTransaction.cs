using Domain.Common;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    public enum InventoryTransactionType
    {
        StockIn = 1,
        SaleStockOut = 2,
        DamageAdjustment = 3,
        ReturnRestock = 4,
        AuditCorrection = 5
    }

    public class InventoryTransaction : ITenantEntity
    {
        [Key]
        public long TransactionId { get; set; }
        public int TenantId { get; set; }
        public int ProductVariantId { get; set; }
        public InventoryTransactionType TransactionType { get; set; }
        public int QuantityDelta { get; set; }
        public int ResultingStock { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? UnitCostPrice { get; set; }
        public string? ReferenceNumber { get; set; }
        public string? Notes { get; set; }
        public int? RecordedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual ProductVariant? ProductVariant { get; set; }
        public virtual Tenant? Tenant { get; set; }
    }
}
