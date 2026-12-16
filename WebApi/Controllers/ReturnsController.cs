using Application.Features.Returns.Commands;
using Application.Features.Returns.DTOs;
using Application.Features.Returns.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace WebApi.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ReturnsController(ISender mediator) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> CreateReturnRequest(
            [FromBody] CreateReturnRequestDto request,
            CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Session invalid. Please sign in."));
            }

            var result = await mediator.Send(new CreateReturnRequestCommand(customerId.Value, request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpGet("customer")]
        public async Task<IActionResult> GetCustomerReturns(CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Session invalid."));
            }

            var result = await mediator.Send(new GetCustomerReturnsQuery(customerId.Value), cancellationToken);
            return Ok(result);
        }

        [HttpGet("order/{orderId:int}")]
        public async Task<IActionResult> GetReturnForOrder(int orderId, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Session invalid."));
            }

            var isStaff = User.IsInRole("SuperAdministrator") || User.IsInRole("Administrator") || User.IsInRole("Seller") || User.IsInRole("StoreAdmin");
            var result = await mediator.Send(new GetReturnForOrderQuery(orderId, customerId.Value, isStaff), cancellationToken);

            if (!result.Success && result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return Ok(result);
        }

        [HttpGet("seller")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> GetSellerReturns(
            [FromQuery] string? status,
            [FromQuery] string? search,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetSellerReturnsQuery(status, search), cancellationToken);
            return Ok(result);
        }

        [HttpPut("{id:int}/approve")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> ApproveReturn(
            int id,
            [FromBody] ReviewReturnRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new ApproveReturnCommand(id, request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpPut("{id:int}/reject")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> RejectReturn(
            int id,
            [FromBody] ReviewReturnRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new RejectReturnCommand(id, request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpPut("{id:int}/receive-and-refund")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> ReceiveAndRefund(
            int id,
            [FromBody] ReceiveAndRefundRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new ReceiveAndRefundCommand(id, request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpPut("{id:int}/dispute")]
        public async Task<IActionResult> EscalateDispute(
            int id,
            [FromBody] EscalateDisputeDto request,
            CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Session invalid."));
            }

            var result = await mediator.Send(new EscalateDisputeCommand(id, customerId.Value, request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpPut("{id:int}/arbitrate")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        public async Task<IActionResult> ArbitrateDispute(
            int id,
            [FromBody] ArbitrateDisputeDto request,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new ArbitrateDisputeCommand(id, request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                return BadRequest(result);
            }

            return Ok(result);
        }

        private int? GetCurrentCustomerId()
        {
            var claim = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out var id) ? id : null;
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
