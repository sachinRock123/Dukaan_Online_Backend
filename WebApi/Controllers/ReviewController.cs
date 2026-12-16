using Application.Features.Reviews.Commands;
using Application.Features.Reviews.DTOs;
using Application.Features.Reviews.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController(IMediator mediator) : ControllerBase
    {
        [HttpGet("product/{productId:int}")]
        public async Task<IActionResult> GetProductReviews(int productId, CancellationToken cancellationToken)
        {
            var currentCustomerId = GetCurrentCustomerId();
            var isStaff = User.IsInRole("SuperAdministrator") || User.IsInRole("Administrator");

            var response = await mediator.Send(new GetProductReviewsQuery(productId, currentCustomerId, isStaff), cancellationToken);
            if (response == null)
            {
                return NotFound(CreateResponse<string>(false, "Product not found."));
            }

            return Ok(CreateResponse(true, "Product reviews retrieved successfully.", response));
        }

        [HttpGet("summary/all")]
        public async Task<IActionResult> GetAllProductRatingSummaries(CancellationToken cancellationToken)
        {
            var summaries = await mediator.Send(new GetAllProductRatingSummariesQuery(), cancellationToken);
            return Ok(CreateResponse(true, "Rating summaries retrieved successfully.", summaries));
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> CreateReview([FromBody] CreateReviewRequest request, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Please sign in to write a review."));
            }

            if (request.Rating < 1 || request.Rating > 5)
            {
                return BadRequest(CreateResponse<string>(false, "Rating must be between 1 and 5 stars."));
            }

            if (string.IsNullOrWhiteSpace(request.Comment))
            {
                return BadRequest(CreateResponse<string>(false, "Review comment cannot be empty."));
            }

            var result = await mediator.Send(new CreateReviewCommand(customerId.Value, request.ProductId, request.Rating, request.Comment), cancellationToken);
            if (result.ProductNotFound)
            {
                return NotFound(CreateResponse<string>(false, "Product not found."));
            }

            if (result.IsUpdated)
            {
                return Ok(CreateResponse(true, "Your review has been updated.", result.Review));
            }

            return CreatedAtAction(
                nameof(GetProductReviews),
                new { productId = request.ProductId },
                CreateResponse(true, "Thank you! Your review has been posted.", result.Review)
            );
        }

        [Authorize]
        [HttpDelete("{reviewId:int}")]
        public async Task<IActionResult> DeleteReview(int reviewId, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Please sign in."));
            }

            var isStaff = User.IsInRole("SuperAdministrator") || User.IsInRole("Administrator");
            var result = await mediator.Send(new DeleteReviewCommand(reviewId, customerId.Value, isStaff), cancellationToken);

            if (result.NotFound)
            {
                return NotFound(CreateResponse<string>(false, "Review not found."));
            }

            if (result.Forbid)
            {
                return Forbid();
            }

            return Ok(CreateResponse(true, "Review deleted successfully.", new { reviewId }));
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
