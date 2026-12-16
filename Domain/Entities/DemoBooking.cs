using System;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities
{
    public enum DemoBookingStatus
    {
        Scheduled = 1,
        Completed = 2,
        Rescheduled = 3,
        Cancelled = 4,
        NoShow = 5
    }

    public class DemoBooking
    {
        [Key]
        public int BookingId { get; set; }
        public int StoreRequestId { get; set; }
        public DateTime ScheduledDate { get; set; }
        public TimeSpan ScheduledStartTime { get; set; }
        public TimeSpan ScheduledEndTime { get; set; }
        public string MeetingFormat { get; set; } = "GoogleMeet";
        public string? MeetingLink { get; set; }
        public DemoBookingStatus Status { get; set; } = DemoBookingStatus.Scheduled;
        public int? ConsultantUserId { get; set; }
        public string? OutcomeNotes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual StoreRequest? StoreRequest { get; set; }
        public virtual Customer? ConsultantUser { get; set; }
    }
}
