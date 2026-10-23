using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Coupons.Commands
{
    public class DeactivateCouponCommandHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<DeactivateCouponCommand, GenericResponse<string>>
    {
        public async Task<GenericResponse<string>> Handle(DeactivateCouponCommand command, CancellationToken cancellationToken)
        {
            var coupon = await dbContext.Coupons
                .FirstOrDefaultAsync(c => c.CouponId == command.CouponId, cancellationToken);

            if (coupon == null)
            {
                return new GenericResponse<string>
                {
                    Success = false,
                    Message = "Coupon not found."
                };
            }

            coupon.IsActive = false;
            await dbContext.SaveChangesAsync(cancellationToken);

            return new GenericResponse<string>
            {
                Success = true,
                Message = $"Coupon '{coupon.Code}' deactivated successfully."
            };
        }
    }
}
