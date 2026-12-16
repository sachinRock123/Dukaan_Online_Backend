using System;
using System.Text.Json.Serialization;

namespace Domain.Entities
{
    public enum StoreRequestStatus
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3,
        InformationRequired = 4,
        UnderReview = 5,
        DemoScheduled = 6,
        DemoCompleted = 7,
        ProposalSent = 8,
        Active = 9
    }

    public class StoreRequest
    {
        public int StoreRequestId { get; set; }
        public string? ReferenceNumber { get; set; } // e.g. "APP-20261021-9B4F"

        // Business Identity
        public string? BusinessName { get; set; }
        public string? BusinessCategory { get; set; }
        public string? TaxIdOrRegistrationNumber { get; set; }
        public string? BusinessAddress { get; set; }
        public string? WebsiteOrSocialUrl { get; set; }
        public string? EstimatedInventoryScale { get; set; }
        public string? SelectedSellingCategoriesJson { get; set; } // e.g. "[1, 2, 5]" selected during wizard

        // Storefront Preference
        public string? StoreName { get; set; }
        public string? DesiredSlug { get; set; }
        public string? CustomDomain { get; set; }
        public string? LogoUrl { get; set; }
        public string? BusinessDescription { get; set; }

        // Owner Contact
        public string? OwnerFirstName { get; set; }
        public string? OwnerLastName { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }

        // Applicant User Link
        public int? RequesterUserId { get; set; }
        public string? RequesterEmail { get; set; }

        // Workflow & Decision Tracking
        public StoreRequestStatus Status { get; set; } = StoreRequestStatus.Pending;
        public string? AdminNotes { get; set; }
        public string? InquiryNotes { get; set; }
        public string? RejectionReason { get; set; }

        // Output Provisioning & Admin Assignment
        public int? CreatedTenantId { get; set; }
        public int? AssignedAdminUserId { get; set; }

        // Timestamps
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }
        public int? ReviewedByUserId { get; set; }
        public DateTime? ResubmittedAt { get; set; }

        public virtual Customer? RequesterUser { get; set; }
        public virtual Customer? AssignedAdminUser { get; set; }
        public virtual Tenant? CreatedTenant { get; set; }
    }
}
