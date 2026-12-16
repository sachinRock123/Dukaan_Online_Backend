using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WebApi.BackgroundServices
{
    public class ScheduledOperationsBackgroundService : BackgroundService
    {
        private readonly IBackgroundJobCoordinator _coordinator;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ScheduledOperationsBackgroundService> _logger;

        public ScheduledOperationsBackgroundService(
            IBackgroundJobCoordinator coordinator,
            IConfiguration configuration,
            ILogger<ScheduledOperationsBackgroundService> logger)
        {
            _coordinator = coordinator;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var isEnabled = _configuration.GetValue<bool>("BackgroundJobs:Enabled", true);
            if (!isEnabled)
            {
                _logger.LogInformation("Scheduled Operations Background Service is disabled via configuration.");
                return;
            }

            var intervalHours = _configuration.GetValue<int>("BackgroundJobs:IntervalHours", 24);
            var runOnStartup = _configuration.GetValue<bool>("BackgroundJobs:RunOnStartup", false);

            _logger.LogInformation("Scheduled Operations Background Service initialized. Cadence: Every {Hours} hour(s). RunOnStartup: {Startup}",
                intervalHours, runOnStartup);

            if (runOnStartup)
            {
                try
                {
                    _logger.LogInformation("Executing initial startup run for Scheduled Operations Background Service.");
                    await _coordinator.RunScheduledOperationsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during background worker startup execution.");
                }
            }

            var interval = TimeSpan.FromHours(intervalHours > 0 ? intervalHours : 24);
            using var timer = new PeriodicTimer(interval);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (await timer.WaitForNextTickAsync(stoppingToken))
                    {
                        await _coordinator.RunScheduledOperationsAsync(stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    _logger.LogInformation("Scheduled Operations Background Service stopping due to application shutdown.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error in Scheduled Operations Background Service timer cycle.");
                }
            }
        }
    }
}
