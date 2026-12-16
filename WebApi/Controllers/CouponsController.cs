using Application.Features.Coupons.Commands;
using Application.Features.Coupons.DTOs;
using Application.Features.Coupons.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CouponsController(ISender mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetActiveCoupons(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetActiveCouponsQuery(), cancellationToken);
            return Ok(result);
        }

        [HttpPost("validate")]
        public async Task<IActionResult> ValidateCoupon([FromBody] ValidateCouponRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request?.Code))
            {
                return BadRequest(CreateResponse<object>(false, "Please enter a valid coupon code."));
            }

            var result = await mediator.Send(new ValidateCouponCommand(request), cancellationToken);
            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> CreateCoupon([FromBody] CreateCouponRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request?.Code))
            {
                return BadRequest(CreateResponse<string>(false, "Coupon code is required."));
            }

            var result = await mediator.Send(new CreateCouponCommand(request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("already exists", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Conflict(result);
                }

                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> DeactivateCoupon(int id, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new DeactivateCouponCommand(id), cancellationToken);
            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        private static GenericResponse<T> CreateResponse<T>(bool success, string message, T? content = default)
        {
            return new GenericResponse<T>
            {
                Success = success,
                Message = message,
                Content = content
            };
        }
    }
}
