using Application.Features.Orders.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Commands
{
    public record CreateOrderCommand(int CustomerId, CreateOrderRequest Request) 
        : IRequest<GenericResponse<OrderResponse>>;
}
