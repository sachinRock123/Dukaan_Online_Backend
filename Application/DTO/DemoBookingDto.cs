using Domain.Entities;
using System;

namespace Application.DTO
{
    public class CreateDemoBookingDto
    {
        public string ReferenceNumber { get; set; } = string.Empty;
        public DateTime ScheduledDate { get; set; }
        public string ScheduledStartTime { get; set; } = "11:00:00";
        public string ScheduledEndTime { get; set; } = "11:45:00";
        public string MeetingFormat { get; set; } = "GoogleMeet";
        public string? Notes { get; set; }
    }

    public class UpdateDemoBookingDto
    {
        public DemoBookingStatus Status { get; set; } = DemoBookingStatus.Scheduled;
        public string? Notes { get; set; }
        public string? RecommendedTemplate { get; set; }
        public string? MeetingLink { get; set; }
    }

    public class DemoBookingDto
    {
        public int BookingId { get; set; }
        public int StoreRequestId { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        public string BusinessName { get; set; } = string.Empty;
        public string BusinessCategory { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public DateTime ScheduledDate { get; set; }
        public string ScheduledStartTime { get; set; } = string.Empty;
        public string ScheduledEndTime { get; set; } = string.Empty;
        public string MeetingFormat { get; set; } = string.Empty;
        public string? MeetingLink { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? RecommendedTemplate { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AvailableSlotDto
    {
        public string SlotId { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
    }
}
