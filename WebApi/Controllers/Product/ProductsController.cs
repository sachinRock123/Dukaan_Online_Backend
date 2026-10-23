using Application.DTO;
using Application.Features.Products.Commands;
using Application.Features.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers.Product
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ProductsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [HttpGet("GetProduct")]
        public async Task<IActionResult> GetProducts(
            [FromQuery] string? searchTerm,
            [FromQuery(Name = "search")] string? search,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            var productSearchTerm = string.IsNullOrWhiteSpace(searchTerm) ? search : searchTerm;
            return Ok(await _mediator.Send(new GetAllProductsQuery(productSearchTerm, pageNumber, pageSize), cancellationToken));
        }

        [HttpGet("GetAllAddProduct")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> GetAllAddProduct(CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new GetAllAddProductQuery(), cancellationToken));
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> CreateProduct([FromBody] ProductDto productDto, CancellationToken cancellationToken)
        {
            var response = await _mediator.Send(new CreateProductCommand(productDto), cancellationToken);
            return Ok(response);
        }

        [HttpPut("{ProductId}")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> UpdateProduct([FromRoute] int ProductId, [FromBody] ProductDto updateProduct, CancellationToken cancellationToken)
        {
            if (updateProduct != null)
            {
                if (updateProduct.ProductId <= 0 && ProductId > 0)
                {
                    updateProduct.ProductId = ProductId;
                }

                var response = await _mediator.Send(new UpdateProductCommand(updateProduct), cancellationToken);
                return Ok(response);
            }
            return BadRequest("Please enter valid product data.");
        }

        [HttpDelete]
        [HttpDelete("{productId}")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> DeleteProduct([FromRoute] int? productId, [FromQuery] int? id, [FromBody] ProductDto? productDto, CancellationToken cancellationToken)
        {
            var targetId = productId ?? id ?? productDto?.ProductId ?? 0;
            if (targetId <= 0)
            {
                return BadRequest("Invalid product ID.");
            }

            var response = await _mediator.Send(new DeleteProductCommand(targetId), cancellationToken);
            return Ok(response);
        }
    }
}
