using Domain.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    public class SubscriptionPlan
    {
        [Key]
        public int PlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal MonthlyPrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal AnnualPrice { get; set; }
        public int MaxProducts { get; set; } = 250;
        public bool AllowCustomDomain { get; set; } = false;
        public string? FeaturesJson { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public enum TenantSubscriptionStatus
    {
        Active = 1,
        PastDue = 2,
        GracePeriod = 3,
        Cancelled = 4,
        Expired = 5
    }

    public class TenantSubscription : ITenantEntity
    {
        [Key]
        public int SubscriptionId { get; set; }
        public int TenantId { get; set; }
        public int PlanId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public TenantSubscriptionStatus Status { get; set; } = TenantSubscriptionStatus.Active;
        public bool AutoRenew { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual Tenant? Tenant { get; set; }
        public virtual SubscriptionPlan? Plan { get; set; }
    }
}
