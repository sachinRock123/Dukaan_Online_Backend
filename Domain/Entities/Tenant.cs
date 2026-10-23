using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Domain.Entities
{
    public class Tenant
    {
        public int TenantId { get; set; }
        public string Slug { get; set; } = string.Empty;           // e.g. "default", "urban-threads"
        public string StoreName { get; set; } = string.Empty;      // e.g. "Style Thread", "Urban Threads"
        public string? CustomDomain { get; set; }                   // e.g. "www.urbanthreads.com"
        public int? OwnerCustomerId { get; set; }
        public TenantStatus Status { get; set; } = TenantStatus.Active;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? ActivatedAt { get; set; }
        public DateTime? SuspendedAt { get; set; }
        public string? SuspensionReason { get; set; }
        public int? SourceApplicationId { get; set; }

        public virtual TenantSettings? Settings { get; set; }
        public virtual Customer? OwnerCustomer { get; set; }
        public virtual StoreRequest? SourceApplication { get; set; }
        public virtual ICollection<TenantUserMembership> Memberships { get; set; } = new List<TenantUserMembership>();
        public virtual ICollection<TenantAuditLog> AuditLogs { get; set; } = new List<TenantAuditLog>();
    }

    public enum TenantStatus
    {
        Active = 1,
        Suspended = 2,
        SetupPending = 3
    }

    public class TenantSettings
    {
        public int TenantSettingsId { get; set; }
        public int TenantId { get; set; }

        // Visual Branding & Styling
        public string? LogoUrl { get; set; }
        public string? FaviconUrl { get; set; }
        public string PrimaryColor { get; set; } = "#111827";      // Dark header/buttons
        public string AccentColor { get; set; } = "#1d4ed8";       // Blue links, highlights
        public string BackgroundColor { get; set; } = "#f8f9fb";
        public string? BannerImageUrl { get; set; }
        public string? HeroTitle { get; set; }
        public string? HeroSubtitle { get; set; }

        // Contact & Social Details
        public string? SupportEmail { get; set; }
        public string? SupportPhone { get; set; }
        public string? InstagramUrl { get; set; }
        public string? FacebookUrl { get; set; }

        // Payments & Store Policies
        public string? RazorpayKeyId { get; set; }
        public string? RazorpayKeySecret { get; set; }
        public string Currency { get; set; } = "INR";
        public decimal FreeShippingThreshold { get; set; } = 500m;
        public decimal DefaultShippingFee { get; set; } = 50m;
        public decimal TaxPercentage { get; set; } = 18m;

        [JsonIgnore]
        public virtual Tenant? Tenant { get; set; }
    }
}
