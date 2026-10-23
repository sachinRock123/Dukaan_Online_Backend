using Application.Features.Returns.DTOs;
using Application.Features.Returns.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Queries
{
    public class GetCustomerReturnsQueryHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<GetCustomerReturnsQuery, GenericResponse<List<ReturnResponseDto>>>
    {
        public async Task<GenericResponse<List<ReturnResponseDto>>> Handle(GetCustomerReturnsQuery request, CancellationToken cancellationToken)
        {
            var returns = await dbContext.ReturnRequests
                .Where(r => r.CustomerId == request.CustomerId)
                .Include(r => r.Order)
                .Include(r => r.ReturnItems)
                    .ThenInclude(ri => ri.Product)
                        .ThenInclude(p => p.ProductVariants)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync(cancellationToken);

            var dtos = returns.Select(r => r.ToDto(r.Order)).ToList();
            return new GenericResponse<List<ReturnResponseDto>>
            {
                Success = true,
                Message = "Customer return requests retrieved.",
                Content = dtos
            };
        }
    }
}
