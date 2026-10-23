using Application.Features.Returns.DTOs;
using Application.Features.Returns.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Queries
{
    public class GetReturnForOrderQueryHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<GetReturnForOrderQuery, GenericResponse<ReturnResponseDto?>>
    {
        public async Task<GenericResponse<ReturnResponseDto?>> Handle(GetReturnForOrderQuery request, CancellationToken cancellationToken)
        {
            var returnRequest = await dbContext.ReturnRequests
                .Include(r => r.Order)
                .Include(r => r.ReturnItems)
                    .ThenInclude(ri => ri.Product)
                        .ThenInclude(p => p.ProductVariants)
                .FirstOrDefaultAsync(r => r.OrderId == request.OrderId, cancellationToken);

            if (returnRequest == null)
            {
                return new GenericResponse<ReturnResponseDto?>
                {
                    Success = true,
                    Message = "No return request for this order.",
                    Content = null
                };
            }

            if (returnRequest.CustomerId != request.CustomerId && !request.IsStaff)
            {
                return new GenericResponse<ReturnResponseDto?>
                {
                    Success = false,
                    Message = "Forbidden: Cannot view return request for another customer's order."
                };
            }

            return new GenericResponse<ReturnResponseDto?>
            {
                Success = true,
                Message = "Return request found.",
                Content = returnRequest.ToDto(returnRequest.Order)
            };
        }
    }
}
