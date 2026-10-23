using Application.Features.Orders.DTOs;
using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Queries
{
    public record GetSellerOrdersQuery(string? Status, string? Search) 
        : IRequest<GenericResponse<List<OrderResponse>>>;
}
