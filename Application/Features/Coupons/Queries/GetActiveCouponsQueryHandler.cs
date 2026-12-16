using Application.Features.Coupons.DTOs;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Coupons.Queries
{
    public class GetActiveCouponsQueryHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<GetActiveCouponsQuery, GenericResponse<List<CouponDto>>>
    {
        public async Task<GenericResponse<List<CouponDto>>> Handle(GetActiveCouponsQuery request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var coupons = await dbContext.Coupons
                .Where(c => c.IsActive && c.ValidFrom <= now && c.ValidUntil >= now && (c.UsageLimit == null || c.TimesUsed < c.UsageLimit))
                .OrderByDescending(c => c.DiscountValue)
                .Select(c => new CouponDto
                {
                    CouponId = c.CouponId,
                    Code = c.Code,
                    Description = c.Description,
                    DiscountType = c.DiscountType,
                    DiscountValue = c.DiscountValue,
                    MinOrderAmount = c.MinOrderAmount,
                    MaxDiscountAmount = c.MaxDiscountAmount,
                    ValidUntil = c.ValidUntil,
                    TimesUsed = c.TimesUsed,
                    UsageLimit = c.UsageLimit
                })
                .ToListAsync(cancellationToken);

            return new GenericResponse<List<CouponDto>>
            {
                Success = true,
                Message = "Active coupons retrieved successfully.",
                Content = coupons
            };
        }
    }
}
