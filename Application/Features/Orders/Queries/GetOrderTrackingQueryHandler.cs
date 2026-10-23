using Application.Features.Orders.DTOs;
using Application.Features.Orders.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Queries
{
    public class GetOrderTrackingQueryHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<GetOrderTrackingQuery, GenericResponse<OrderTrackingResponse>>
    {
        public async Task<GenericResponse<OrderTrackingResponse>> Handle(GetOrderTrackingQuery request, CancellationToken cancellationToken)
        {
            var order = await dbContext.Order
                .Include(o => o.Customer)
                .FirstOrDefaultAsync(o => o.OrderId == request.OrderId, cancellationToken);

            if (order == null)
            {
                return new GenericResponse<OrderTrackingResponse>
                {
                    Success = false,
                    Message = "Order not found."
                };
            }

            if (!request.IsStaff && order.CustomerId != request.CustomerId)
            {
                return new GenericResponse<OrderTrackingResponse>
                {
                    Success = false,
                    Message = "Forbidden: Cannot access tracking for another customer's order."
                };
            }

            var tracking = order.BuildTrackingResponse();

            return new GenericResponse<OrderTrackingResponse>
            {
                Success = true,
                Message = "Tracking details retrieved.",
                Content = tracking
            };
        }
    }
}
