using Application.DTO;
using Application.Features.Brands.Commands;
using Application.Features.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers.Brand
{
    [Route("api/[controller]")]
    [ApiController]
    public class BrandController(IMediator _mediator) : ControllerBase
    {
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllBrands(CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new GetAllBrandsQuery(), cancellationToken));
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        public async Task<IActionResult> CreateBrand([FromBody] BrandDto brandRequest, CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new CreateBrandCommand(brandRequest), cancellationToken));
        }

        [HttpPut]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        public async Task<IActionResult> UpdateBrand([FromBody] BrandDto updateBrandRequest, CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new UpdateBrandCommand(updateBrandRequest), cancellationToken));
        }

        [HttpDelete("{BrandId}")]
        [HttpDelete]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        public async Task<IActionResult> DeleteBrand([FromRoute] int? BrandId, [FromQuery] int? id, [FromBody] BrandDto? brandDto, CancellationToken cancellationToken)
        {
            var targetId = BrandId ?? id ?? brandDto?.BrandId ?? 0;
            return Ok(await _mediator.Send(new DeleteBrandCommand(targetId), cancellationToken));
        }
    }
}
