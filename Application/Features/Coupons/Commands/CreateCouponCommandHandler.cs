using Application.Features.Coupons.DTOs;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Coupons.Commands
{
    public class CreateCouponCommandHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<CreateCouponCommand, GenericResponse<Coupon>>
    {
        public async Task<GenericResponse<Coupon>> Handle(CreateCouponCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;

            if (request == null || string.IsNullOrWhiteSpace(request.Code))
            {
                return new GenericResponse<Coupon>
                {
                    Success = false,
                    Message = "Coupon code is required."
                };
            }

            var normalizedCode = request.Code.Trim().ToUpperInvariant();
            var exists = await dbContext.Coupons.AnyAsync(c => c.Code.ToUpper() == normalizedCode, cancellationToken);
            if (exists)
            {
                return new GenericResponse<Coupon>
                {
                    Success = false,
                    Message = $"A coupon with code '{normalizedCode}' already exists."
                };
            }

            if (request.DiscountValue <= 0)
            {
                return new GenericResponse<Coupon>
                {
                    Success = false,
                    Message = "Discount value must be greater than zero."
                };
            }

            var coupon = new Coupon
            {
                Code = normalizedCode,
                Description = string.IsNullOrWhiteSpace(request.Description) ? $"{normalizedCode} Promo" : request.Description.Trim(),
                DiscountType = request.DiscountType == 2 ? 2 : 1,
                DiscountValue = request.DiscountValue,
                MinOrderAmount = Math.Max(0, request.MinOrderAmount),
                MaxDiscountAmount = request.MaxDiscountAmount,
                ValidFrom = request.ValidFrom ?? DateTime.UtcNow,
                ValidUntil = request.ValidUntil ?? DateTime.UtcNow.AddMonths(1),
                UsageLimit = request.UsageLimit,
                TimesUsed = 0,
                IsActive = true
            };

            dbContext.Coupons.Add(coupon);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new GenericResponse<Coupon>
            {
                Success = true,
                Message = "Coupon created successfully.",
                Content = coupon
            };
        }
    }
}
