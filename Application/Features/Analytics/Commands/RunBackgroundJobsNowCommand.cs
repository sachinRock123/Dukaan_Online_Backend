using Application.Common.Interfaces;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Analytics.Commands
{
    public record RunBackgroundJobsNowCommand : IRequest<BackgroundJobExecutionResult>;

    public class RunBackgroundJobsNowCommandHandler(IBackgroundJobCoordinator backgroundJobCoordinator) : IRequestHandler<RunBackgroundJobsNowCommand, BackgroundJobExecutionResult>
    {
        public async Task<BackgroundJobExecutionResult> Handle(RunBackgroundJobsNowCommand request, CancellationToken cancellationToken)
        {
            return await backgroundJobCoordinator.TriggerRunNowAsync(cancellationToken);
        }
    }
}
