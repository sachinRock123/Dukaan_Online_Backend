using Application.Features.Cart.DTOs;
using Application.Features.CartFeature.Commands;
using Application.Features.CartFeature.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers.Cart
{
    [Route("api/[controller]")]
    [ApiController]
    public class CartController(IMediator _mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetCartDataById([FromQuery] int customerId, CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new GetCartByCustomerIdQuery(customerId), cancellationToken));
        }

        [HttpGet("validate")]
        [HttpPost("validate")]
        public async Task<IActionResult> ValidateCartCheckout([FromQuery] int? customerId, [FromBody] ValidateCartCheckoutRequest? body, CancellationToken cancellationToken)
        {
            var targetCustomerId = customerId ?? body?.CustomerId ?? 0;
            var result = await _mediator.Send(new ValidateCartCheckoutQuery(targetCustomerId), cancellationToken);
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartCommand cartData, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(cartData, cancellationToken);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpPut]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCart([FromRoute] int? id, [FromBody] UpdateCartCommand updateCartData, CancellationToken cancellationToken)
        {
            if (id.HasValue && id.Value > 0 && updateCartData != null)
            {
                updateCartData.CartId = id.Value;
                if (updateCartData.Entity != null)
                {
                    updateCartData.Entity.CartId = id.Value;
                }
            }

            var result = await _mediator.Send(updateCartData, cancellationToken);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpDelete]
        [HttpDelete("{cartId}")]
        public async Task<IActionResult> ClearCart([FromRoute] int? cartId, [FromQuery] int? id, CancellationToken cancellationToken)
        {
            var targetId = cartId ?? id ?? 0;
            return Ok(await _mediator.Send(new DeleteCartItemCommand(targetId), cancellationToken));
        }
    }
}
