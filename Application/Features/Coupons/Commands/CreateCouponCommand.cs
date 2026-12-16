using Application.Features.Coupons.DTOs;
using Domain.Entities;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Coupons.Commands
{
    public record CreateCouponCommand(CreateCouponRequest Request) 
        : IRequest<GenericResponse<Coupon>>;
}
