using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Common.Interfaces
{
    public class BackgroundJobStatusDto
    {
        public bool IsEnabled { get; set; }
        public bool IsRunning { get; set; }
        public int IntervalHours { get; set; }
        public int LowStockThreshold { get; set; }
        public DateTime? LastRunUtc { get; set; }
        public DateTime? NextRunUtc { get; set; }
        public int RunCount { get; set; }
        public string? LastExecutionSummary { get; set; }
        public string? LastError { get; set; }
    }

    public class BackgroundJobExecutionResult
    {
        public bool Success { get; set; }
        public DateTime ExecutedAtUtc { get; set; }
        public int TenantsProcessed { get; set; }
        public int LowStockAlertsDispatched { get; set; }
        public int ExpiredCouponsDeactivated { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
    }

    public interface IBackgroundJobCoordinator
    {
        BackgroundJobStatusDto GetStatus();
        Task<BackgroundJobExecutionResult> RunScheduledOperationsAsync(CancellationToken cancellationToken = default);
        Task<BackgroundJobExecutionResult> TriggerRunNowAsync(CancellationToken cancellationToken = default);
    }
}
