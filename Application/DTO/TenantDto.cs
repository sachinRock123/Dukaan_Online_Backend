using Domain.Entities;
using System;

namespace Application.DTO
{
    public class TenantDto
    {
        public int TenantId { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
        public string? CustomDomain { get; set; }
        public bool IsCnameVerified { get; set; }
        public string SslStatus { get; set; } = "PendingDnsVerification";
        public DateTime? LastDnsCheckAt { get; set; }
        public string? DnsVerificationDetails { get; set; }
        public string ExpectedCnameTarget { get; set; } = "domains.dukaanonline.com";
        public int? OwnerCustomerId { get; set; }
        public TenantStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ActivatedAt { get; set; }
        public DateTime? SuspendedAt { get; set; }
        public string? SuspensionReason { get; set; }
        public string? SuspensionNotes { get; set; }
        public int? SuspendedByUserId { get; set; }
        public IndustryType IndustryType { get; set; } = IndustryType.ClothingFashion;
        public string? PrimaryDomain { get; set; }
        public int? SourceApplicationId { get; set; }
        public TenantSettingsDto? Settings { get; set; }
    }

    public class TenantHoldRequestDto
    {
        public bool PutOnHold { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }

    public class VerifyCustomDomainRequestDto
    {
        public string? CustomDomain { get; set; }
    }

    public class TenantSettingsDto
    {
        public int TenantSettingsId { get; set; }
        public int TenantId { get; set; }

        public string? LogoUrl { get; set; }
        public string? FaviconUrl { get; set; }
        public string PrimaryColor { get; set; } = "#111827";
        public string AccentColor { get; set; } = "#1d4ed8";
        public string BackgroundColor { get; set; } = "#f8f9fb";
        public string? BannerImageUrl { get; set; }
        public string? HeroTitle { get; set; }
        public string? HeroSubtitle { get; set; }

        public string? SupportEmail { get; set; }
        public string? SupportPhone { get; set; }
        public string? InstagramUrl { get; set; }
        public string? FacebookUrl { get; set; }

        public string? RazorpayKeyId { get; set; }
        public string Currency { get; set; } = "INR";
        public decimal FreeShippingThreshold { get; set; } = 500m;
        public decimal DefaultShippingFee { get; set; } = 50m;
        public decimal TaxPercentage { get; set; } = 18m;
    }

    public class CreateTenantDto
    {
        public required string Slug { get; set; }
        public required string StoreName { get; set; }
        public string? CustomDomain { get; set; }
        public bool IsCnameVerified { get; set; }
        public string SslStatus { get; set; } = "PendingDnsVerification";
        public DateTime? LastDnsCheckAt { get; set; }
        public string? DnsVerificationDetails { get; set; }
        public string ExpectedCnameTarget { get; set; } = "domains.dukaanonline.com";
        public int? OwnerCustomerId { get; set; }
        public string? PrimaryColor { get; set; }
        public string? AccentColor { get; set; }
        public string? LogoUrl { get; set; }
    }

    public class UpdateTenantSettingsDto
    {
        public string? StoreName { get; set; }
        public string? LogoUrl { get; set; }
        public string? FaviconUrl { get; set; }
        public string? PrimaryColor { get; set; }
        public string? AccentColor { get; set; }
        public string? BackgroundColor { get; set; }
        public string? BannerImageUrl { get; set; }
        public string? HeroTitle { get; set; }
        public string? HeroSubtitle { get; set; }

        public string? SupportEmail { get; set; }
        public string? SupportPhone { get; set; }
        public string? InstagramUrl { get; set; }
        public string? FacebookUrl { get; set; }

        public string? RazorpayKeyId { get; set; }
        public string? RazorpayKeySecret { get; set; }
        public string? Currency { get; set; }
        public decimal? FreeShippingThreshold { get; set; }
        public decimal? DefaultShippingFee { get; set; }
        public decimal? TaxPercentage { get; set; }
    }
}
