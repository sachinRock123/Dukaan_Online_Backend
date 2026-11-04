using Application.DTO;
using Application.Features.Products.Commands;
using Application.Features.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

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
            if (productDto == null)
            {
                return BadRequest(new GenericResponse<ProductDto>
                {
                    Success = false,
                    Error = "Invalid Request",
                    Message = "Product data cannot be null."
                });
            }

            var response = await _mediator.Send(new CreateProductCommand(productDto), cancellationToken);
            if (!response.Success)
            {
                if (response.Error == "Unauthorized" || response.Error == "Forbidden")
                {
                    return StatusCode(StatusCodes.Status403Forbidden, response);
                }
                if (response.Error == "Not Found")
                {
                    return NotFound(response);
                }
                if (response.Error == "Database Error" || response.Error == "Internal Server Error")
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, response);
                }
                return BadRequest(response);
            }

            return Ok(response);
        }

        [HttpPut("{ProductId}")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> UpdateProduct([FromRoute] int ProductId, [FromBody] ProductDto updateProduct, CancellationToken cancellationToken)
        {
            if (updateProduct == null)
            {
                return BadRequest(new GenericResponse<string>
                {
                    Success = false,
                    Error = "Invalid Request",
                    Message = "Please enter valid product data."
                });
            }

            if (updateProduct.ProductId <= 0 && ProductId > 0)
            {
                updateProduct.ProductId = ProductId;
            }

            var response = await _mediator.Send(new UpdateProductCommand(updateProduct), cancellationToken);
            if (!response.Success)
            {
                if (response.Error == "Forbidden")
                {
                    return StatusCode(StatusCodes.Status403Forbidden, response);
                }
                if (response.Error == "Not Found" || response.Error == "Not Found or Forbidden")
                {
                    return NotFound(response);
                }
                return BadRequest(response);
            }

            return Ok(response);
        }

        [HttpDelete]
        [HttpDelete("{productId}")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> DeleteProduct([FromRoute] int? productId, [FromQuery] int? id, [FromBody] ProductDto? productDto, CancellationToken cancellationToken)
        {
            var targetId = productId ?? id ?? productDto?.ProductId ?? 0;
            if (targetId <= 0)
            {
                return BadRequest(new GenericResponse<string>
                {
                    Success = false,
                    Error = "Invalid Product ID",
                    Message = "Invalid product ID."
                });
            }

            var response = await _mediator.Send(new DeleteProductCommand(targetId), cancellationToken);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
    }
}
