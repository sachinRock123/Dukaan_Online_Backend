using Application.Features.Returns.DTOs;
using Application.Features.Returns.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Queries
{
    public class GetSellerReturnsQueryHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<GetSellerReturnsQuery, GenericResponse<List<ReturnResponseDto>>>
    {
        public async Task<GenericResponse<List<ReturnResponseDto>>> Handle(GetSellerReturnsQuery request, CancellationToken cancellationToken)
        {
            var query = dbContext.ReturnRequests
                .Include(r => r.Order)
                .Include(r => r.Customer)
                .Include(r => r.ReturnItems)
                    .ThenInclude(ri => ri.Product)
                        .ThenInclude(p => p.ProductVariants)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Status) && !request.Status.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                if (Enum.TryParse<ReturnStatus>(request.Status, true, out var parsedStatus))
                {
                    query = query.Where(r => r.Status == parsedStatus);
                }
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim().ToLowerInvariant();
                query = query.Where(r =>
                    r.ReturnRequestId.ToString().Contains(term) ||
                    r.OrderId.ToString().Contains(term) ||
                    r.Reason.ToLower().Contains(term) ||
                    (r.Customer != null && (r.Customer.FirstName.ToLower().Contains(term) ||
                                            r.Customer.LastName.ToLower().Contains(term) ||
                                            r.Customer.Email.ToLower().Contains(term))));
            }

            var returns = await query
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync(cancellationToken);

            var dtos = returns.Select(r => r.ToDto(r.Order)).ToList();
            return new GenericResponse<List<ReturnResponseDto>>
            {
                Success = true,
                Message = "Store return requests retrieved.",
                Content = dtos
            };
        }
    }
}
