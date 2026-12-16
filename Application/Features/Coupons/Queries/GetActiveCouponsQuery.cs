using Application.Features.Coupons.DTOs;
using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.Coupons.Queries
{
    public record GetActiveCouponsQuery() 
        : IRequest<GenericResponse<List<CouponDto>>>;
}
