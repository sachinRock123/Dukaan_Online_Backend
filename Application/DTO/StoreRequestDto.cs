using Domain.Entities;
using System;
using System.Collections.Generic;

namespace Application.DTO
{
    public class CreateStoreRequestDto
    {
        // Business Profile
        public string BusinessName { get; set; } = string.Empty;
        public string BusinessCategory { get; set; } = string.Empty;
        public string? TaxIdOrRegistrationNumber { get; set; }
        public string? BusinessAddress { get; set; }
        public string? WebsiteOrSocialUrl { get; set; }
        public string? EstimatedInventoryScale { get; set; }

        // Storefront
        public string StoreName { get; set; } = string.Empty;
        public string DesiredSlug { get; set; } = string.Empty;
        public string? CustomDomain { get; set; }
        public string? LogoUrl { get; set; }
        public string? BusinessDescription { get; set; }

        // Owner Contact
        public string OwnerFirstName { get; set; } = string.Empty;
        public string OwnerLastName { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;

        // Optional applicant user link if logged in
        public int? RequesterUserId { get; set; }

        // Selected Selling Categories (Fashion Marketplace)
        public List<int>? SelectedCategoryIds { get; set; }
    }

    public class ResubmitStoreRequestDto
    {
        public string ReferenceNumber { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public string? BusinessName { get; set; }
        public string? BusinessCategory { get; set; }
        public string? TaxIdOrRegistrationNumber { get; set; }
        public string? BusinessAddress { get; set; }
        public string? WebsiteOrSocialUrl { get; set; }
        public string? EstimatedInventoryScale { get; set; }
        public string? StoreName { get; set; }
        public string? CustomDomain { get; set; }
        public string? BusinessDescription { get; set; }
        public string? OwnerFirstName { get; set; }
        public string? OwnerLastName { get; set; }
        public string? ContactPhone { get; set; }
        public string? ApplicantNotes { get; set; }
    }

    public class ReviewStoreRequestDto
    {
        public string? Notes { get; set; }
        public string? AdminNotes { get; set; }
        public string? InquiryNotes { get; set; }
        public string? RejectionReason { get; set; }
        public IndustryType? AssignedIndustryType { get; set; }
        public string? Subdomain { get; set; }
        public string? LogoUrl { get; set; }

        // Optional immediate admin assignment upon approval
        public int? AssignAdminUserId { get; set; }
        public bool? CreateNewAdmin { get; set; }
        public string? AdminEmail { get; set; }
        public string? AdminFirstName { get; set; }
        public string? AdminLastName { get; set; }
        public string? AdminPassword { get; set; }
    }

    public class AssignStoreAdminDto
    {
        public int? UserId { get; set; }
        public bool CreateNew { get; set; } = false;
        public string? Email { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Password { get; set; }
    }

    public class StoreRequestDto
    {
        public int StoreRequestId { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;

        // Business
        public string BusinessName { get; set; } = string.Empty;
        public string BusinessCategory { get; set; } = string.Empty;
        public string? TaxIdOrRegistrationNumber { get; set; }
        public string? BusinessAddress { get; set; }
        public string? WebsiteOrSocialUrl { get; set; }
        public string? EstimatedInventoryScale { get; set; }

        // Storefront
        public string StoreName { get; set; } = string.Empty;
        public string DesiredSlug { get; set; } = string.Empty;
        public string? CustomDomain { get; set; }
        public string? LogoUrl { get; set; }
        public string? BusinessDescription { get; set; }

        // Owner Contact
        public string OwnerFirstName { get; set; } = string.Empty;
        public string OwnerLastName { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;

        // Applicant
        public int? RequesterUserId { get; set; }
        public string RequesterEmail { get; set; } = string.Empty;

        // Status & Notes
        public StoreRequestStatus Status { get; set; }
        public string StatusName => Status.ToString();
        public string? AdminNotes { get; set; }
        public string? InquiryNotes { get; set; }
        public string? RejectionReason { get; set; }
        public IndustryType? AssignedIndustryType { get; set; }
        public string? Subdomain { get; set; }

        // Output & Assignment
        public int? CreatedTenantId { get; set; }
        public string? CreatedTenantSlug { get; set; }
        public int? AssignedAdminUserId { get; set; }
        public string? AssignedAdminEmail { get; set; }

        // Timestamps
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public int? ReviewedByUserId { get; set; }
        public DateTime? ResubmittedAt { get; set; }
    }

    public class StoreApplicationStatusDto
    {
        public string ReferenceNumber { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
        public string DesiredSlug { get; set; } = string.Empty;
        public string BusinessName { get; set; } = string.Empty;
        public string BusinessCategory { get; set; } = string.Empty;
        public StoreRequestStatus Status { get; set; }
        public string StatusName => Status.ToString();
        public string? InquiryNotes { get; set; }
        public string? RejectionReason { get; set; }
        public IndustryType? AssignedIndustryType { get; set; }
        public string? Subdomain { get; set; }
        public string? LogoUrl { get; set; }
        public string? AdminNotes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime? ResubmittedAt { get; set; }
        public string? CreatedTenantSlug { get; set; }
        public string? CustomDomain { get; set; }
    }

    public class EligibleAdminDto
    {
        public int UserId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new List<string>();
        public List<string> AssignedStores { get; set; } = new List<string>();
    }
}
