using Application.Common.Interfaces;
using Application.Features.Analytics.Commands;
using Application.Features.Analytics.DTOs;
using Application.Features.Analytics.Queries;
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
    public class AnalyticsController(IMediator mediator) : ControllerBase
    {
        [HttpGet("platform")]
        [Authorize(Roles = "SuperAdministrator")]
        public async Task<IActionResult> GetPlatformAnalytics(CancellationToken cancellationToken)
        {
            var response = await mediator.Send(new GetPlatformAnalyticsQuery(), cancellationToken);
            return Ok(CreateResponse(true, "Platform analytics retrieved successfully.", response));
        }

        [HttpGet("seller")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> GetSellerAnalytics(
            [FromQuery] string? timeRange,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            CancellationToken cancellationToken)
        {
            var response = await mediator.Send(new GetSellerAnalyticsQuery(timeRange, startDate, endDate), cancellationToken);
            return Ok(CreateResponse(true, "Store analytics retrieved successfully.", response));
        }

        [HttpGet("low-stock")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> GetLowStockItems(CancellationToken cancellationToken)
        {
            var response = await mediator.Send(new GetLowStockItemsQuery(), cancellationToken);
            return Ok(CreateResponse(true, "Low stock items retrieved successfully.", response));
        }

        [HttpPost("stock-alerts/trigger")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> TriggerStockAlertEmail(CancellationToken cancellationToken)
        {
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            var result = await mediator.Send(new TriggerStockAlertEmailCommand(userEmail), cancellationToken);

            if (!result.HasLowStock)
            {
                return Ok(CreateResponse<object>(true, result.Message));
            }

            return Ok(CreateResponse(true, result.Message, result.Response));
        }

        [HttpGet("background-jobs/status")]
        [Authorize(Roles = "SuperAdministrator")]
        public async Task<IActionResult> GetBackgroundJobsStatus(CancellationToken cancellationToken)
        {
            var status = await mediator.Send(new GetBackgroundJobsStatusQuery(), cancellationToken);
            return Ok(CreateResponse(true, "Background job status retrieved successfully.", status));
        }

        [HttpPost("background-jobs/run-now")]
        [Authorize(Roles = "SuperAdministrator")]
        public async Task<IActionResult> RunBackgroundJobsNow(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new RunBackgroundJobsNowCommand(), cancellationToken);
            return Ok(CreateResponse(result.Success, result.Summary, result));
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
