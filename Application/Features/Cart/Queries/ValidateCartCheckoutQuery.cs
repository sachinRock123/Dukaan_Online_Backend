using Application.Features.Cart.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.CartFeature.Queries
{
    public record ValidateCartCheckoutQuery(int CustomerId) : IRequest<GenericResponse<CartCheckoutValidationResponse>>;
}
