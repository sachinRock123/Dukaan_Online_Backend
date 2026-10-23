using Application.Features.Orders.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Commands
{
    public record UpdateOrderStatusCommand(int OrderId, UpdateOrderStatusRequest Request) 
        : IRequest<GenericResponse<OrderResponse>>;
}
