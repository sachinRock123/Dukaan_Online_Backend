using System;
using System.Collections.Generic;

namespace Application.Features.Orders.DTOs
{
    public class OrderTrackingResponse
    {
        public int OrderId { get; set; }
        public string CurrentStatus { get; set; } = string.Empty;
        public string? Courier { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? EstimatedDeliveryDate { get; set; }
        public string? CancellationReason { get; set; }
        public List<TrackingMilestone> Milestones { get; set; } = [];
    }

    public class TrackingMilestone
    {
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime? Timestamp { get; set; }
        public bool IsCompleted { get; set; }
        public bool IsCurrent { get; set; }
    }
}
