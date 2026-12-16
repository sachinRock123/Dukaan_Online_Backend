using Application.Features.Coupons.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Coupons.Commands
{
    public record ValidateCouponCommand(ValidateCouponRequest Request) 
        : IRequest<GenericResponse<ValidateCouponResponse>>;
}
