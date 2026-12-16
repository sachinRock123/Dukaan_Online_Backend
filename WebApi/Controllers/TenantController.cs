using Application.DTO;
using Application.Features.Tenants.Commands;
using Application.Features.Tenants.DTOs;
using Application.Features.Tenants.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TenantController(ISender mediator) : ControllerBase
    {
        /// <summary>
        /// Retrieves the current tenant's storefront configuration and styling.
        /// Public endpoint used by frontend to brand the store dynamically.
        /// </summary>
        [HttpGet("current")]
        [ProducesResponseType(typeof(TenantDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCurrentTenant(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetCurrentTenantQuery(), cancellationToken);
            if (!result.Success)
            {
                return NotFound(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Lists all tenants registered on the platform.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<TenantDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllTenants(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetAllTenantsQuery(), cancellationToken);
            return Ok(result.Content);
        }

        /// <summary>
        /// Retrieves a tenant by ID or unique slug.
        /// </summary>
        [HttpGet("{idOrSlug}")]
        [ProducesResponseType(typeof(TenantDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetTenant(string idOrSlug, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetTenantByIdOrSlugQuery(idOrSlug), cancellationToken);
            if (!result.Success)
            {
                return NotFound(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Creates a new tenant and its initial storefront branding settings.
        /// Only Super Administrator can provision a new store directly.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(TenantDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateTenant([FromBody] CreateTenantDto request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new CreateTenantCommand(request), cancellationToken);
            if (!result.Success)
            {
                return BadRequest(new { message = result.Message });
            }

            return CreatedAtAction(nameof(GetTenant), new { idOrSlug = result.Content?.Slug }, result.Content);
        }

        /// <summary>
        /// Updates the current tenant's store settings, branding, colors, or credentials.
        /// Accessible by SuperAdministrator, Administrator, and StoreAdmin.
        /// </summary>
        [HttpPut("settings")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(TenantSettingsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateCurrentTenantSettings([FromBody] UpdateTenantSettingsDto request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new UpdateTenantSettingsCommand(
                null,
                request,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator"),
                HttpContext.Connection.RemoteIpAddress?.ToString()), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Updates settings for a specific tenant by tenant ID.
        /// Accessible by SuperAdministrator, Administrator, and StoreAdmin.
        /// </summary>
        [HttpPut("{tenantId:int}/settings")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(TenantSettingsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateTenantSettings(int tenantId, [FromBody] UpdateTenantSettingsDto request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new UpdateTenantSettingsCommand(
                tenantId,
                request,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator"),
                HttpContext.Connection.RemoteIpAddress?.ToString()), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Checks if a proposed store slug is available or already reserved/taken.
        /// Public endpoint used in real-time onboarding wizard.
        /// </summary>
        [HttpGet("requests/check-slug")]
        [AllowAnonymous]
        public async Task<IActionResult> CheckSlugAvailability([FromQuery] string slug, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new CheckSlugAvailabilityQuery(slug), cancellationToken);
            if (!result.Success)
            {
                return BadRequest(result.Content ?? new SlugAvailabilityResult { Available = false, Reason = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Submits a new store owner application.
        /// Generates a unique tracking reference number (APP-YYYYMMDD-XXXX).
        /// Public endpoint accessible by prospective business owners.
        /// </summary>
        [HttpPost("requests")]
        [HttpPost("request-store")]
        [HttpPost("apply")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> SubmitStoreApplication([FromBody] CreateStoreRequestDto request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new SubmitStoreApplicationCommand(
                request,
                GetCurrentUserId(),
                GetCurrentUserEmail()), cancellationToken);

            if (!result.Success)
            {
                return BadRequest(new { message = result.Message });
            }

            return CreatedAtAction(nameof(GetStoreRequestById), new { id = result.Content?.StoreRequestId }, result.Content);
        }

        /// <summary>
        /// Public endpoint to check the live status of an onboarding application.
        /// </summary>
        [HttpGet("requests/status")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(StoreApplicationStatusDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetApplicationStatus([FromQuery] string referenceNumber, [FromQuery] string email, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetApplicationStatusQuery(referenceNumber, email), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("required", System.StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new { message = result.Message });
                }

                return NotFound(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Public endpoint for an applicant to provide requested details and resubmit an application.
        /// </summary>
        [HttpPut("requests/{referenceNumber}/resubmit")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(StoreApplicationStatusDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ResubmitApplication(string referenceNumber, [FromBody] ResubmitStoreRequestDto request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new ResubmitApplicationCommand(referenceNumber, request), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Lists store applications.
        /// SuperAdministrator sees all applications; Platform Admins see their submitted applications.
        /// </summary>
        [HttpGet("requests")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(IEnumerable<StoreRequestDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStoreRequests([FromQuery] string? status, [FromQuery] string? search, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetStoreRequestsQuery(
                status,
                search,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator")), cancellationToken);

            return Ok(result.Content);
        }

        /// <summary>
        /// Retrieves a single store application by ID.
        /// </summary>
        [HttpGet("requests/{id:int}")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStoreRequestById(int id, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetStoreRequestByIdQuery(
                id,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator")), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                return NotFound(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Requests additional information from an applicant.
        /// Restricted to SuperAdministrator.
        /// </summary>
        [HttpPost("requests/{id:int}/request-info")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> RequestInformation(int id, [FromBody] ReviewStoreRequestDto reviewDto, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new RequestInformationCommand(id, reviewDto, GetCurrentUserId()), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Approves a store application and provisions the new tenant.
        /// Can immediately assign an admin or leave as SetupPending until admin assignment.
        /// Restricted to SuperAdministrator.
        /// </summary>
        [HttpPost("requests/{id:int}/approve")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ApproveStoreRequest(int id, [FromBody] ReviewStoreRequestDto? reviewDto, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new ApproveStoreRequestCommand(
                id,
                reviewDto,
                GetCurrentUserId(),
                HttpContext.Connection.RemoteIpAddress?.ToString()), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Assigns an admin to an approved store application, transitioning the store to Active.
        /// Restricted to SuperAdministrator.
        /// </summary>
        [HttpPost("requests/{id:int}/assign-admin")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> AssignStoreAdmin(int id, [FromBody] AssignStoreAdminDto request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new AssignStoreAdminCommand(
                id,
                request,
                GetCurrentUserId(),
                HttpContext.Connection.RemoteIpAddress?.ToString()), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Rejects a store request with administrative reason.
        /// Restricted to SuperAdministrator.
        /// </summary>
        [HttpPost("requests/{id:int}/reject")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> RejectStoreRequest(int id, [FromBody] ReviewStoreRequestDto? reviewDto, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new RejectStoreRequestCommand(id, reviewDto, GetCurrentUserId()), cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Retrieves platform users eligible for assignment as StoreAdmin.
        /// Restricted to SuperAdministrator.
        /// </summary>
        [HttpGet("eligible-admins")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(IEnumerable<EligibleAdminDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetEligibleAdmins(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetEligibleAdminsQuery(), cancellationToken);
            return Ok(result.Content);
        }

        /// <summary>
        /// Retrieves all memberships (Admins, Sellers, Customers) for a specific tenant.
        /// </summary>
        [HttpGet("{tenantId:int}/memberships")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(IEnumerable<TenantMembershipDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetTenantMemberships(int tenantId, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetTenantMembershipsQuery(
                tenantId,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator")), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Assigns or updates a user's role (StoreAdmin, StoreSeller, StoreCustomer) within a tenant.
        /// </summary>
        [HttpPost("{tenantId:int}/assign-role")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(TenantMembershipDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> AssignStoreRole(int tenantId, [FromBody] StoreAssignRoleDto request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new AssignStoreRoleCommand(
                tenantId,
                request,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator"),
                HttpContext.Connection.RemoteIpAddress?.ToString()), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Revokes a user's role within a tenant.
        /// </summary>
        [HttpPost("{tenantId:int}/revoke-role")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> RevokeStoreRole(int tenantId, [FromBody] StoreAssignRoleDto request, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new RevokeStoreRoleCommand(
                tenantId,
                request,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator"),
                HttpContext.Connection.RemoteIpAddress?.ToString()), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                if (result.Message != null && result.Message.Contains("not found", System.StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(new { success = true, message = result.Message });
        }

        /// <summary>
        /// Retrieves tenant audit log history with search, action filtering, date ranges, and pagination (Super Administrator only).
        /// </summary>
        [HttpGet("audit-logs")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(PagedAuditLogsResultDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllAuditLogs(
            [FromQuery] string? search,
            [FromQuery] string? action,
            [FromQuery] int? tenantId,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            CancellationToken cancellationToken = default)
        {
            var result = await mediator.Send(new GetTenantAuditLogsQuery(
                tenantId,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator"),
                search,
                action,
                startDate,
                endDate,
                page,
                pageSize), cancellationToken);

            return Ok(result.Content);
        }

        /// <summary>
        /// Retrieves all distinct audit action types for filter selectors.
        /// </summary>
        [HttpGet("audit-logs/actions")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAuditLogActions(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetAuditLogActionsQuery(), cancellationToken);
            return Ok(result.Content);
        }

        /// <summary>
        /// Retrieves audit logs for a specific tenant with search, filtering, and pagination.
        /// </summary>
        [HttpGet("{tenantId:int}/audit-logs")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(PagedAuditLogsResultDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetTenantAuditLogs(
            int tenantId,
            [FromQuery] string? search,
            [FromQuery] string? action,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            CancellationToken cancellationToken = default)
        {
            var result = await mediator.Send(new GetTenantAuditLogsQuery(
                tenantId,
                GetCurrentUserId(),
                User.IsInRole("SuperAdministrator"),
                search,
                action,
                startDate,
                endDate,
                page,
                pageSize), cancellationToken);

            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Forbidden", System.StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Verifies CNAME and SSL status for a tenant custom domain.
        /// </summary>
        [HttpPost("{tenantId:int}/verify-domain")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(TenantDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> VerifyCustomDomain(
            int tenantId,
            [FromBody] VerifyCustomDomainRequestDto? request,
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            var result = await mediator.Send(new VerifyCustomDomainCnameCommand(
                tenantId,
                request?.CustomDomain,
                userId,
                ip), cancellationToken);

            if (!result.Success)
            {
                return BadRequest(new { message = result.Message, content = result.Content });
            }

            return Ok(result.Content);
        }

        /// <summary>
        /// Places an active store ON HOLD or reactivates it (Super Administrator only).
        /// When a store is on hold, public storefront and checkout return HTTP 503,
        /// but the seller can still log in to view invoices, billing, and hold notices.
        /// </summary>
        [HttpPost("{tenantId:int}/hold")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(TenantDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> SetTenantHoldStatus(int tenantId, [FromBody] TenantHoldRequestDto request, CancellationToken cancellationToken)
        {
            var adminUserId = GetCurrentUserId();
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            var result = await mediator.Send(new SetTenantHoldStatusCommand(tenantId, request, adminUserId, ip), cancellationToken);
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

        private string GetCurrentUserEmail()
        {
            return User.FindFirst(ClaimTypes.Email)?.Value
                   ?? User.FindFirst("email")?.Value
                   ?? User.FindFirst(ClaimTypes.Name)?.Value
                   ?? User.FindFirst("sub")?.Value
                   ?? "unknown@dukaanonline.com";
        }
    }
}
