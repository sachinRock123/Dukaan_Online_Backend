using Application.Features.Coupons.DTOs;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Coupons.Commands
{
    public class ValidateCouponCommandHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<ValidateCouponCommand, GenericResponse<ValidateCouponResponse>>
    {
        public async Task<GenericResponse<ValidateCouponResponse>> Handle(ValidateCouponCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;

            if (request == null || string.IsNullOrWhiteSpace(request.Code))
            {
                return new GenericResponse<ValidateCouponResponse>
                {
                    Success = false,
                    Message = "Please enter a valid coupon code."
                };
            }

            var normalizedCode = request.Code.Trim().ToUpperInvariant();
            var coupon = await dbContext.Coupons
                .FirstOrDefaultAsync(c => c.Code.ToUpper() == normalizedCode, cancellationToken);

            if (coupon == null || !coupon.IsActive)
            {
                return new GenericResponse<ValidateCouponResponse>
                {
                    Success = false,
                    Message = $"Coupon code '{request.Code.Trim()}' is not valid."
                };
            }

            var now = DateTime.UtcNow;
            if (coupon.ValidFrom > now || coupon.ValidUntil < now)
            {
                return new GenericResponse<ValidateCouponResponse>
                {
                    Success = false,
                    Message = $"Coupon '{coupon.Code}' has expired."
                };
            }

            if (coupon.UsageLimit.HasValue && coupon.TimesUsed >= coupon.UsageLimit.Value)
            {
                return new GenericResponse<ValidateCouponResponse>
                {
                    Success = false,
                    Message = $"Coupon '{coupon.Code}' has reached its maximum usage limit."
                };
            }

            if (request.Subtotal < coupon.MinOrderAmount)
            {
                return new GenericResponse<ValidateCouponResponse>
                {
                    Success = false,
                    Message = $"Coupon '{coupon.Code}' requires a minimum order subtotal of ₹{coupon.MinOrderAmount:N2}. Add more items to apply!"
                };
            }

            decimal discountAmount;
            if (coupon.DiscountType == 1) // Percentage
            {
                discountAmount = Math.Round((request.Subtotal * coupon.DiscountValue) / 100m, 2);
                if (coupon.MaxDiscountAmount.HasValue && discountAmount > coupon.MaxDiscountAmount.Value)
                {
                    discountAmount = coupon.MaxDiscountAmount.Value;
                }
            }
            else // Fixed Amount
            {
                discountAmount = Math.Min(coupon.DiscountValue, request.Subtotal);
            }

            var newSubtotal = Math.Max(0, request.Subtotal - discountAmount);

            return new GenericResponse<ValidateCouponResponse>
            {
                Success = true,
                Message = $"Coupon '{coupon.Code}' applied! You saved ₹{discountAmount:N2}.",
                Content = new ValidateCouponResponse
                {
                    CouponId = coupon.CouponId,
                    Code = coupon.Code,
                    Description = coupon.Description,
                    DiscountType = coupon.DiscountType,
                    DiscountValue = coupon.DiscountValue,
                    DiscountAmount = discountAmount,
                    NewSubtotal = newSubtotal
                }
            };
        }
    }
}
