using Application.DTO;
using Domain.Entities;
using System;

namespace Application.Features.Tenants.Mappers
{
    public static class TenantMapper
    {
        public static TenantDto MapToDto(Tenant tenant)
        {
            return new TenantDto
            {
                TenantId = tenant.TenantId,
                Slug = tenant.Slug,
                StoreName = tenant.StoreName,
                CustomDomain = tenant.CustomDomain,
                IsCnameVerified = tenant.IsCnameVerified,
                SslStatus = tenant.SslStatus,
                LastDnsCheckAt = tenant.LastDnsCheckAt,
                DnsVerificationDetails = tenant.DnsVerificationDetails,
                ExpectedCnameTarget = tenant.ExpectedCnameTarget,
                OwnerCustomerId = tenant.OwnerCustomerId,
                Status = tenant.Status,
                CreatedAt = tenant.CreatedAt,
                ActivatedAt = tenant.ActivatedAt,
                SuspendedAt = tenant.SuspendedAt,
                SuspensionReason = tenant.SuspensionReason,
                SuspensionNotes = tenant.SuspensionNotes,
                SuspendedByUserId = tenant.SuspendedByUserId,
                IndustryType = tenant.IndustryType,
                PrimaryDomain = tenant.PrimaryDomain,
                SourceApplicationId = tenant.SourceApplicationId,
                Settings = tenant.Settings != null ? MapToSettingsDto(tenant.Settings) : null
            };
        }

        public static TenantSettingsDto MapToSettingsDto(TenantSettings settings)
        {
            return new TenantSettingsDto
            {
                TenantSettingsId = settings.TenantSettingsId,
                TenantId = settings.TenantId,
                LogoUrl = settings.LogoUrl,
                FaviconUrl = settings.FaviconUrl,
                PrimaryColor = settings.PrimaryColor,
                AccentColor = settings.AccentColor,
                BackgroundColor = settings.BackgroundColor,
                BannerImageUrl = settings.BannerImageUrl,
                HeroTitle = settings.HeroTitle,
                HeroSubtitle = settings.HeroSubtitle,
                SupportEmail = settings.SupportEmail,
                SupportPhone = settings.SupportPhone,
                InstagramUrl = settings.InstagramUrl,
                FacebookUrl = settings.FacebookUrl,
                RazorpayKeyId = settings.RazorpayKeyId,
                Currency = settings.Currency,
                FreeShippingThreshold = settings.FreeShippingThreshold,
                DefaultShippingFee = settings.DefaultShippingFee,
                TaxPercentage = settings.TaxPercentage
            };
        }

        public static StoreRequestDto MapToStoreRequestDto(StoreRequest req)
        {
            return new StoreRequestDto
            {
                StoreRequestId = req.StoreRequestId,
                ReferenceNumber = req.ReferenceNumber ?? string.Empty,
                BusinessName = req.BusinessName ?? string.Empty,
                BusinessCategory = req.BusinessCategory ?? string.Empty,
                TaxIdOrRegistrationNumber = req.TaxIdOrRegistrationNumber,
                BusinessAddress = req.BusinessAddress,
                WebsiteOrSocialUrl = req.WebsiteOrSocialUrl,
                EstimatedInventoryScale = req.EstimatedInventoryScale,
                StoreName = req.StoreName ?? string.Empty,
                DesiredSlug = req.DesiredSlug ?? string.Empty,
                CustomDomain = req.CustomDomain,
                LogoUrl = req.LogoUrl,
                BusinessDescription = req.BusinessDescription,
                OwnerFirstName = req.OwnerFirstName ?? string.Empty,
                OwnerLastName = req.OwnerLastName ?? string.Empty,
                ContactEmail = req.ContactEmail ?? string.Empty,
                ContactPhone = req.ContactPhone ?? string.Empty,
                RequesterUserId = req.RequesterUserId,
                RequesterEmail = req.RequesterEmail ?? string.Empty,
                Status = req.Status,
                AdminNotes = req.AdminNotes,
                InquiryNotes = req.InquiryNotes,
                RejectionReason = req.RejectionReason,
                CreatedTenantId = req.CreatedTenantId,
                CreatedTenantSlug = req.CreatedTenant?.Slug,
                AssignedAdminUserId = req.AssignedAdminUserId,
                AssignedAdminEmail = req.AssignedAdminUser?.Email,
                CreatedAt = req.CreatedAt,
                ReviewedAt = req.ReviewedAt,
                ReviewedByUserId = req.ReviewedByUserId,
                ResubmittedAt = req.ResubmittedAt
            };
        }

        public static void ApplySettingsUpdate(TenantSettings settings, UpdateTenantSettingsDto request)
        {
            if (request.LogoUrl != null) settings.LogoUrl = request.LogoUrl;
            if (request.FaviconUrl != null) settings.FaviconUrl = request.FaviconUrl;
            if (!string.IsNullOrWhiteSpace(request.PrimaryColor)) settings.PrimaryColor = request.PrimaryColor;
            if (!string.IsNullOrWhiteSpace(request.AccentColor)) settings.AccentColor = request.AccentColor;
            if (!string.IsNullOrWhiteSpace(request.BackgroundColor)) settings.BackgroundColor = request.BackgroundColor;
            if (request.BannerImageUrl != null) settings.BannerImageUrl = request.BannerImageUrl;
            if (request.HeroTitle != null) settings.HeroTitle = request.HeroTitle;
            if (request.HeroSubtitle != null) settings.HeroSubtitle = request.HeroSubtitle;
            if (request.SupportEmail != null) settings.SupportEmail = request.SupportEmail;
            if (request.SupportPhone != null) settings.SupportPhone = request.SupportPhone;
            if (request.InstagramUrl != null) settings.InstagramUrl = request.InstagramUrl;
            if (request.FacebookUrl != null) settings.FacebookUrl = request.FacebookUrl;
            if (request.RazorpayKeyId != null) settings.RazorpayKeyId = request.RazorpayKeyId;
            if (request.RazorpayKeySecret != null) settings.RazorpayKeySecret = request.RazorpayKeySecret;
            if (!string.IsNullOrWhiteSpace(request.Currency)) settings.Currency = request.Currency;
            if (request.FreeShippingThreshold.HasValue) settings.FreeShippingThreshold = request.FreeShippingThreshold.Value;
            if (request.DefaultShippingFee.HasValue) settings.DefaultShippingFee = request.DefaultShippingFee.Value;
            if (request.TaxPercentage.HasValue) settings.TaxPercentage = request.TaxPercentage.Value;
        }
    }
}
