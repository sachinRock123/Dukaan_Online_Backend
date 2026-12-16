using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Domain.Entities
{
    public enum IndustryType
    {
        KiranaGrocery = 1,
        ClothingFashion = 2,
        FoodRestaurant = 3,
        Electronics = 4,
        Pharmacy = 5,
        Hardware = 6,
        General = 99
    }

    public enum TenantStatus
    {
        Active = 1,
        OnHold = 2,
        Suspended = 3,
        SetupPending = 4
    }

    public class Tenant
    {
        public int TenantId { get; set; }
        public string Slug { get; set; } = string.Empty;           // e.g. "default", "urban-threads"
        public string StoreName { get; set; } = string.Empty;      // e.g. "Style Thread", "Urban Threads"
        public IndustryType IndustryType { get; set; } = IndustryType.ClothingFashion;
        public string? PrimaryDomain { get; set; }                  // e.g. "freshmart.platform.com"
        public string? CustomDomain { get; set; }                   // e.g. "www.urbanthreads.com"
        public bool IsCnameVerified { get; set; } = false;
        public string SslStatus { get; set; } = "PendingDnsVerification";
        public DateTime? LastDnsCheckAt { get; set; }
        public string? DnsVerificationDetails { get; set; }
        public string ExpectedCnameTarget { get; set; } = "domains.dukaanonline.com";
        public int? OwnerCustomerId { get; set; }
        public TenantStatus Status { get; set; } = TenantStatus.Active;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? ActivatedAt { get; set; }
        public DateTime? SuspendedAt { get; set; }
        public string? SuspensionReason { get; set; }
        public string? SuspensionNotes { get; set; }
        public int? SuspendedByUserId { get; set; }
        public int? SourceApplicationId { get; set; }

        public virtual TenantSettings? Settings { get; set; }
        public virtual Customer? OwnerCustomer { get; set; }
        public virtual StoreRequest? SourceApplication { get; set; }
        public virtual ICollection<TenantUserMembership> Memberships { get; set; } = new List<TenantUserMembership>();
        public virtual ICollection<TenantAuditLog> AuditLogs { get; set; } = new List<TenantAuditLog>();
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
        public string? OperationalHoursJson { get; set; }

        [JsonIgnore]
        public virtual Tenant? Tenant { get; set; }
    }
}
