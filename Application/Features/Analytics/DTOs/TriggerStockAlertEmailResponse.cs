using System;

namespace Application.Features.Analytics.DTOs
{
    public class TriggerStockAlertEmailResponse
    {
        public string Recipient { get; set; } = string.Empty;
        public int CriticalItemsCount { get; set; }
        public DateTime DispatchedAt { get; set; }
    }
}
