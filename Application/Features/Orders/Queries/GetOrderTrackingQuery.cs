using Application.Features.Orders.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Queries
{
    public record GetOrderTrackingQuery(int OrderId, int CustomerId, bool IsStaff) 
        : IRequest<GenericResponse<OrderTrackingResponse>>;
}
