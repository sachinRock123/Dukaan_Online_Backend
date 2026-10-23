using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reviews.Commands
{
    public class DeleteReviewResult
    {
        public bool NotFound { get; set; }
        public bool Forbid { get; set; }
        public int ReviewId { get; set; }
    }

    public record DeleteReviewCommand(int ReviewId, int CustomerId, bool IsStaff) : IRequest<DeleteReviewResult>;

    public class DeleteReviewCommandHandler(IApplicationDbcontext dbContext) : IRequestHandler<DeleteReviewCommand, DeleteReviewResult>
    {
        public async Task<DeleteReviewResult> Handle(DeleteReviewCommand request, CancellationToken cancellationToken)
        {
            var review = await dbContext.Review
                .FirstOrDefaultAsync(r => r.ReviewId == request.ReviewId, cancellationToken);

            if (review == null)
            {
                return new DeleteReviewResult { NotFound = true };
            }

            if (!request.IsStaff && review.CustomerId != request.CustomerId)
            {
                return new DeleteReviewResult { Forbid = true };
            }

            dbContext.Review.Remove(review);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new DeleteReviewResult { ReviewId = request.ReviewId };
        }
    }
}
