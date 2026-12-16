using Application.Features.Orders.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Commands
{
    public record CancelOrderCommand(int OrderId, int CustomerId, bool IsStaff, CancelOrderRequest? Request) 
        : IRequest<GenericResponse<OrderResponse>>;
}
