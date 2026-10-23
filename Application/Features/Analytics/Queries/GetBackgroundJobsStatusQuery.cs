using Application.Common.Interfaces;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Analytics.Queries
{
    public record GetBackgroundJobsStatusQuery : IRequest<BackgroundJobStatusDto>;

    public class GetBackgroundJobsStatusQueryHandler(IBackgroundJobCoordinator backgroundJobCoordinator) : IRequestHandler<GetBackgroundJobsStatusQuery, BackgroundJobStatusDto>
    {
        public Task<BackgroundJobStatusDto> Handle(GetBackgroundJobsStatusQuery request, CancellationToken cancellationToken)
        {
            var status = backgroundJobCoordinator.GetStatus();
            return Task.FromResult(status);
        }
    }
}
