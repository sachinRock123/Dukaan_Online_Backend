using Application.DTO;
using Application.Features.Categories.Commands;
using Application.Features.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers.Categories
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController(IMediator _mediator) : ControllerBase
    {
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllCategories(CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new GetAllCategoriesQuery(), cancellationToken));
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        public async Task<IActionResult> CreateCategory([FromBody] CategoryDto categoryRequest, CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new CreateCategoryCommand(categoryRequest), cancellationToken));
        }

        [HttpPut]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        public async Task<IActionResult> UpdateCategory([FromBody] CategoryDto updateCategoryRequest, CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new UpdateCategoryCommand(updateCategoryRequest), cancellationToken));
        }

        [HttpDelete("{id}")]
        [HttpDelete]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        public async Task<IActionResult> DeleteCategory([FromRoute] int? id, [FromQuery] int? categoryId, [FromBody] CategoryDto? categoryDto, CancellationToken cancellationToken)
        {
            var targetId = id ?? categoryId ?? categoryDto?.CategoryId ?? 0;
            return Ok(await _mediator.Send(new DeleteCategoryCommand(targetId), cancellationToken));
        }
    }
}
