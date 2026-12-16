using Application.DTO;
using Application.Features.DemoBookings.Commands;
using Application.Features.DemoBookings.Queries;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers
{
    [Route("api/demo-bookings")]
    [ApiController]
    public class DemoBookingController : ControllerBase
    {
        private readonly ISender _mediator;

        public DemoBookingController(ISender mediator)
        {
            _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        }

        /// <summary>
        /// Retrieves available consultation call time slots.
        /// Public endpoint used on the store application and booking wizard.
        /// </summary>
        [HttpGet("available-slots")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(IEnumerable<AvailableSlotDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAvailableSlots([FromQuery] DateTime? date, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetAvailableSlotsQuery(date), cancellationToken);
            return Ok(result.Content);
        }

        /// <summary>
        /// Schedules a new demo or consultation call with Super Admin.
        /// Linked to an existing store application reference number.
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [ProducesResponseType(typeof(DemoBookingDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> ScheduleDemo([FromBody] CreateDemoBookingDto request, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new CreateDemoBookingCommand(request), cancellationToken);
            if (!result.Success)
            {
                return BadRequest(new { message = result.Message });
            }

            return CreatedAtAction(nameof(GetDemoBookingByReference), new { referenceNumber = result.Content?.ReferenceNumber }, result.Content);
        }

        /// <summary>
        /// Retrieves the scheduled demo booking for a specific store application reference number.
        /// </summary>
        [HttpGet("by-reference/{referenceNumber}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(DemoBookingDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetDemoBookingByReference(string referenceNumber, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetDemoBookingByReferenceQuery(referenceNumber), cancellationToken);
            if (!result.Success)
            {
                return NotFound(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Lists all demo/consultation bookings across the platform.
        /// Super Administrator access only.
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(IEnumerable<DemoBookingDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllDemoBookings([FromQuery] DemoBookingStatus? status, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetAllDemoBookingsQuery(status), cancellationToken);
            return Ok(result.Content);
        }

        /// <summary>
        /// Updates a demo booking's status, consultation notes, and recommended storefront template.
        /// Super Administrator access only.
        /// </summary>
        [HttpPatch("{id:int}")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(DemoBookingDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateDemoBooking(int id, [FromBody] UpdateDemoBookingDto request, CancellationToken cancellationToken)
        {
            var adminId = GetCurrentUserId();
            var result = await _mediator.Send(new UpdateDemoBookingCommand(id, request, adminId), cancellationToken);
            if (!result.Success)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst("userId")?.Value
                        ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? User.FindFirst("id")?.Value
                        ?? User.FindFirst("sub")?.Value;
            return int.TryParse(claim, out var id) ? id : 0;
        }
    }
}
