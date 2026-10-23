using Application.Features.Orders.Commands;
using Application.Features.Orders.DTOs;
using Application.Features.Orders.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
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
    public class OrdersController(ISender mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetOrders(CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            var result = await mediator.Send(new GetCustomerOrdersQuery(customerId.Value), cancellationToken);
            return Ok(result);
        }

        [HttpGet("seller")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> GetSellerOrders(
            [FromQuery] string? status,
            [FromQuery] string? search,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetSellerOrdersQuery(status, search), cancellationToken);
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            if (request.CustomerId != customerId.Value)
            {
                return Forbid();
            }

            if (request.Items.Count == 0 || request.Total < 0)
            {
                return BadRequest(CreateResponse<string>(false, "Order details are invalid."));
            }

            var result = await mediator.Send(new CreateOrderCommand(customerId.Value, request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && (result.Message.Contains("stock", System.StringComparison.OrdinalIgnoreCase) ||
                                               result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase) ||
                                               result.Message.Contains("invalid", System.StringComparison.OrdinalIgnoreCase)))
                {
                    return BadRequest(result);
                }

                return StatusCode(StatusCodes.Status500InternalServerError, result);
            }

            return Ok(result);
        }

        [HttpPut("{orderId:int}/status")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> UpdateOrderStatus(
            int orderId,
            [FromBody] UpdateOrderStatusRequest request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Status))
            {
                return BadRequest(CreateResponse<string>(false, "Status is required."));
            }

            var result = await mediator.Send(new UpdateOrderStatusCommand(orderId, request), cancellationToken);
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

        [HttpPost("{orderId:int}/cancel")]
        public async Task<IActionResult> CancelOrder(
            int orderId,
            [FromBody] CancelOrderRequest? request,
            CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            var isStaff = User.IsInRole("SuperAdministrator") || User.IsInRole("Administrator") || User.IsInRole("Seller");
            var result = await mediator.Send(new CancelOrderCommand(orderId, customerId.Value, isStaff, request), cancellationToken);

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

        [HttpGet("{orderId:int}/tracking")]
        public async Task<IActionResult> GetOrderTracking(int orderId, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            var isStaff = User.IsInRole("SuperAdministrator") || User.IsInRole("Administrator") || User.IsInRole("Seller");
            var result = await mediator.Send(new GetOrderTrackingQuery(orderId, customerId.Value, isStaff), cancellationToken);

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

        private int? GetCurrentCustomerId()
        {
            var customerIdValue = User.FindFirst("userId")?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(customerIdValue, out var customerId) ? customerId : null;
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
