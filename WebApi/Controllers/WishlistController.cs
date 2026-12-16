using Application.Features.WishlistFeature.Commands;
using Application.Features.WishlistFeature.DTOs;
using Application.Features.WishlistFeature.Queries;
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
    public class WishlistController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetWishlist(CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            var response = await mediator.Send(new GetCustomerWishlistQuery(customerId.Value), cancellationToken);
            return Ok(CreateResponse(true, "Wishlist retrieved successfully.", response));
        }

        [HttpGet("ids")]
        public async Task<IActionResult> GetWishlistProductIds(CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            var productIds = await mediator.Send(new GetWishlistProductIdsQuery(customerId.Value), cancellationToken);
            return Ok(CreateResponse(true, "Wishlist product IDs retrieved.", productIds));
        }

        [HttpPost("{productId:int}")]
        public async Task<IActionResult> AddToWishlist(int productId, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            var result = await mediator.Send(new AddToWishlistCommand(customerId.Value, productId), cancellationToken);
            if (result.NotFound)
            {
                return NotFound(CreateResponse<string>(false, result.Message));
            }

            return Ok(CreateResponse(true, result.Message, new { isWishlisted = result.IsWishlisted, wishlistId = result.WishlistId, productId = result.ProductId }));
        }

        [HttpDelete("{productId:int}")]
        public async Task<IActionResult> RemoveFromWishlist(int productId, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            var result = await mediator.Send(new RemoveFromWishlistCommand(customerId.Value, productId), cancellationToken);
            if (result.NotFound)
            {
                return NotFound(CreateResponse<string>(false, result.Message));
            }

            return Ok(CreateResponse(true, result.Message, new { isWishlisted = result.IsWishlisted, productId = result.ProductId }));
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
