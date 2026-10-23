using System;

namespace Domain.Entities
{
    public class TenantUserMembership
    {
        public int TenantUserMembershipId { get; set; }
        public int TenantId { get; set; }
        public int UserId { get; set; }
        public string Role { get; set; } = "StoreCustomer"; // StoreAdmin, StoreSeller, StoreCustomer
        public MembershipStatus Status { get; set; } = MembershipStatus.Active;
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
        public int? AssignedByUserId { get; set; }
        public DateTime? RevokedAt { get; set; }

        public virtual Tenant Tenant { get; set; } = null!;
        public virtual Customer User { get; set; } = null!;
        public virtual Customer? AssignedByUser { get; set; }
    }

    public enum MembershipStatus
    {
        Active = 1,
        Suspended = 2,
        Revoked = 3
    }
}
