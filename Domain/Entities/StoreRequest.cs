using System;
using System.Text.Json.Serialization;

namespace Domain.Entities
{
    public enum StoreRequestStatus
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3
    }

    public class StoreRequest
    {
        public int StoreRequestId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public string DesiredSlug { get; set; } = string.Empty;
        public string? BusinessDescription { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public int RequesterUserId { get; set; }
        public string RequesterEmail { get; set; } = string.Empty;
        public StoreRequestStatus Status { get; set; } = StoreRequestStatus.Pending;
        public string? AdminNotes { get; set; }
        public int? CreatedTenantId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }
        public int? ReviewedByUserId { get; set; }

        public virtual Customer? RequesterUser { get; set; }
        public virtual Tenant? CreatedTenant { get; set; }
    }
}
