using Domain.Common;
using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    public enum DiscountType
    {
        Percentage = 1,
        Fixed = 2
    }

    public class Coupon : ITenantEntity
    {
        public int CouponId { get; set; }
        public int TenantId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DiscountType { get; set; } = 1; // 1: Percentage, 2: Fixed

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountValue { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal MinOrderAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? MaxDiscountAmount { get; set; }

        public DateTime ValidFrom { get; set; }
        public DateTime ValidUntil { get; set; }
        public int? UsageLimit { get; set; }
        public int TimesUsed { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }
}
