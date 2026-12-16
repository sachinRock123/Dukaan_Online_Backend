using Application.DTO;
using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.CartFeature.Queries
{
    public record GetCartByCustomerIdQuery(int CustomerId) : IRequest<GenericResponse<List<CartDto>>>;
}
