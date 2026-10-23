using System;

namespace Application.Features.Orders.DTOs
{
    public class UpdateOrderStatusRequest
    {
        public string Status { get; set; } = string.Empty;
        public string? Courier { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? EstimatedDeliveryDate { get; set; }
        public string? Reason { get; set; }
    }
}
