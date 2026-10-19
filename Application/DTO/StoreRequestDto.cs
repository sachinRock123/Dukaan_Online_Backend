using Domain.Entities;
using System;

namespace Application.DTO
{
    public class CreateStoreRequestDto
    {
        public string StoreName { get; set; } = string.Empty;
        public string DesiredSlug { get; set; } = string.Empty;
        public string? BusinessDescription { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
    }

    public class ReviewStoreRequestDto
    {
        public string? Notes { get; set; }
        public string? AdminNotes { get; set; }
    }

    public class StoreRequestDto
    {
        public int StoreRequestId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public string DesiredSlug { get; set; } = string.Empty;
        public string? BusinessDescription { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public int RequesterUserId { get; set; }
        public string RequesterEmail { get; set; } = string.Empty;
        public StoreRequestStatus Status { get; set; }
        public string StatusName => Status.ToString();
        public string? AdminNotes { get; set; }
        public int? CreatedTenantId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public int? ReviewedByUserId { get; set; }
    }
}
