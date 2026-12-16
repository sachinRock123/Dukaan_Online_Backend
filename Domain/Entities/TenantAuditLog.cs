using System;

namespace Domain.Entities
{
    public class TenantAuditLog
    {
        public int AuditLogId { get; set; }
        public int TenantId { get; set; }
        public int ActorUserId { get; set; }
        public string Action { get; set; } = string.Empty; // e.g. ADMIN_ASSIGNED, ROLE_REVOKED, STORE_SETTINGS_UPDATED
        public string? Details { get; set; }
        public string? IpAddress { get; set; }
        public string? PreviousStateJson { get; set; }
        public string? NewStateJson { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual Tenant Tenant { get; set; } = null!;
        public virtual Customer ActorUser { get; set; } = null!;
    }
}
