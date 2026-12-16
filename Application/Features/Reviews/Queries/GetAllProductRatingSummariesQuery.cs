using Application.Features.Reviews.DTOs;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reviews.Queries
{
    public record GetAllProductRatingSummariesQuery : IRequest<List<ProductRatingSummaryDto>>;

    public class GetAllProductRatingSummariesQueryHandler(IApplicationDbcontext dbContext) : IRequestHandler<GetAllProductRatingSummariesQuery, List<ProductRatingSummaryDto>>
    {
        public async Task<List<ProductRatingSummaryDto>> Handle(GetAllProductRatingSummariesQuery request, CancellationToken cancellationToken)
        {
            return await dbContext.Review
                .GroupBy(r => r.ProductId)
                .Select(g => new ProductRatingSummaryDto
                {
                    ProductId = g.Key,
                    AverageRating = Math.Round(g.Average(r => (double)r.Rating), 1),
                    TotalReviews = g.Count()
                })
                .ToListAsync(cancellationToken);
        }
    }
}
