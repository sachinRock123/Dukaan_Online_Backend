using Application.DTO.Fashion;
using Application.Features.Fashion.Commands;
using Application.Features.Fashion.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FashionController(ISender mediator) : ControllerBase
    {
        /// <summary>
        /// Retrieves the hierarchical Fashion category structure with subcategories, icons and display order.
        /// </summary>
        [HttpGet("categories")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(List<FashionCategoryDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetFashionCategoriesQuery(), cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Retrieves products for the unified Fashion marketplace with dynamic filters.
        /// </summary>
        [HttpGet("marketplace")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(FashionMarketplaceResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMarketplaceProducts(
            [FromQuery] string? category,
            [FromQuery] string? subcategory,
            [FromQuery] string? store,
            [FromQuery] string? gender,
            [FromQuery] string? size,
            [FromQuery] string? color,
            [FromQuery] string? fabric,
            [FromQuery] string? occasion,
            [FromQuery] string? activityType,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] int? minDiscount,
            [FromQuery] double? minRating,
            [FromQuery] string? search,
            [FromQuery] string? sortBy,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 24,
            CancellationToken cancellationToken = default)
        {
            var query = new GetFashionMarketplaceProductsQuery
            {
                CategorySlug = category,
                SubcategorySlug = subcategory,
                StoreSlug = store,
                Gender = gender,
                Size = size,
                Color = color,
                Fabric = fabric,
                Occasion = occasion,
                ActivityType = activityType,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                MinDiscount = minDiscount,
                MinRating = minRating,
                SearchTerm = search,
                SortBy = sortBy,
                PageNumber = page,
                PageSize = pageSize
            };

            var result = await mediator.Send(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Retrieves fashion stores and boutiques, filterable by selling category.
        /// </summary>
        [HttpGet("stores")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(List<FashionStoreDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStores([FromQuery] string? category, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetFashionStoresQuery(category), cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Retrieves the selling categories configured for a specific store.
        /// </summary>
        [HttpGet("stores/{tenantId:int}/categories")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(StoreSellingCategoriesDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStoreSellingCategories(int tenantId, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetStoreSellingCategoriesQuery(tenantId), cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Updates the selling categories configured for a store.
        /// Accessible by SuperAdministrator, Administrator, and StoreAdmin.
        /// </summary>
        [HttpPut("stores/{tenantId:int}/categories")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(StoreSellingCategoriesDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateStoreSellingCategories(
            int tenantId,
            [FromBody] UpdateStoreSellingCategoriesDto request,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new UpdateStoreSellingCategoriesCommand(tenantId, request.CategoryIds), cancellationToken);
            return Ok(result);
        }
    }
}
