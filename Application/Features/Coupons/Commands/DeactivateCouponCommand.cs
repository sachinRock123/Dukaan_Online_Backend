using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Coupons.Commands
{
    public record DeactivateCouponCommand(int CouponId) 
        : IRequest<GenericResponse<string>>;
}
