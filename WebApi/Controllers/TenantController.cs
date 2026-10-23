using Application.DTO;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;

namespace WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TenantController : ControllerBase
    {
        private readonly IApplicationDbcontext _context;
        private readonly ITenantContext _tenantContext;
        private readonly UserManager<Domain.Entities.Customer>? _userManager;

        public TenantController(IApplicationDbcontext context, ITenantContext tenantContext, UserManager<Domain.Entities.Customer>? userManager = null)
        {
            _context = context;
            _tenantContext = tenantContext;
            _userManager = userManager;
        }

        /// <summary>
        /// Retrieves the current tenant's storefront configuration and styling.
        /// Public endpoint used by frontend to brand the store dynamically.
        /// </summary>
        [HttpGet("current")]
        [ProducesResponseType(typeof(TenantDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCurrentTenant(CancellationToken cancellationToken)
        {
            var tenant = _tenantContext.CurrentTenant;

            if (tenant == null)
            {
                // Fallback: look up default tenant
                tenant = await _context.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .OrderBy(t => t.TenantId)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            if (tenant == null)
            {
                return NotFound(new { message = "No active tenant found." });
            }

            // Ensure settings are loaded
            if (tenant.Settings == null)
            {
                tenant.Settings = await _context.TenantSettings
                    .FirstOrDefaultAsync(s => s.TenantId == tenant.TenantId, cancellationToken);
            }

            var dto = MapToDto(tenant);
            return Ok(dto);
        }

        /// <summary>
        /// Lists all tenants registered on the platform.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<TenantDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllTenants(CancellationToken cancellationToken)
        {
            var tenants = await _context.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .OrderBy(t => t.TenantId)
                .ToListAsync(cancellationToken);

            var dtos = tenants.Select(MapToDto);
            return Ok(dtos);
        }

        /// <summary>
        /// Retrieves a tenant by ID or unique slug.
        /// </summary>
        [HttpGet("{idOrSlug}")]
        [ProducesResponseType(typeof(TenantDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetTenant(string idOrSlug, CancellationToken cancellationToken)
        {
            Tenant? tenant;
            if (int.TryParse(idOrSlug, out var id))
            {
                tenant = await _context.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .FirstOrDefaultAsync(t => t.TenantId == id, cancellationToken);
            }
            else
            {
                tenant = await _context.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .FirstOrDefaultAsync(t => t.Slug.ToLower() == idOrSlug.ToLower(), cancellationToken);
            }

            if (tenant == null)
            {
                return NotFound(new { message = $"Tenant '{idOrSlug}' not found." });
            }

            return Ok(MapToDto(tenant));
        }

        /// <summary>
        /// Provisions a new tenant with dedicated branding and settings.
        /// Only Super Administrator can provision a new store directly.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(TenantDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateTenant([FromBody] CreateTenantDto request, CancellationToken cancellationToken)
        {
            var slug = request.Slug.Trim().ToLowerInvariant();

            var exists = await _context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == slug, cancellationToken);

            if (exists)
            {
                return BadRequest(new { message = $"Tenant slug '{slug}' is already taken." });
            }

            var tenant = new Tenant
            {
                Slug = slug,
                StoreName = request.StoreName.Trim(),
                CustomDomain = string.IsNullOrWhiteSpace(request.CustomDomain) ? null : request.CustomDomain.Trim().ToLowerInvariant(),
                OwnerCustomerId = request.OwnerCustomerId,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Tenants.AddAsync(tenant, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            var settings = new TenantSettings
            {
                TenantId = tenant.TenantId,
                LogoUrl = request.LogoUrl,
                PrimaryColor = !string.IsNullOrWhiteSpace(request.PrimaryColor) ? request.PrimaryColor : "#111827",
                AccentColor = !string.IsNullOrWhiteSpace(request.AccentColor) ? request.AccentColor : "#1d4ed8",
                BackgroundColor = "#f8f9fb",
                Currency = "INR",
                FreeShippingThreshold = 500m,
                DefaultShippingFee = 50m,
                TaxPercentage = 18m
            };

            await _context.TenantSettings.AddAsync(settings, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            tenant.Settings = settings;
            return CreatedAtAction(nameof(GetTenant), new { idOrSlug = tenant.Slug }, MapToDto(tenant));
        }

        /// <summary>
        /// Updates the current tenant's store settings, branding, colors, or credentials.
        /// Accessible by SuperAdministrator and Administrator (Platform Admin).
        /// <summary>
        /// Updates the current tenant's store settings, branding, colors, or credentials.
        /// Accessible by SuperAdministrator, Administrator, and StoreAdmin.
        /// </summary>
        [HttpPut("settings")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(TenantSettingsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateCurrentTenantSettings([FromBody] UpdateTenantSettingsDto request, CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.CurrentTenantId ?? 1;

            var isSuperAdmin = User.IsInRole("SuperAdministrator");
            var currentUserId = GetCurrentUserId();

            if (!isSuperAdmin)
            {
                var isStoreAdmin = await _context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == currentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return Forbid();
                }
            }

            var settings = await _context.TenantSettings
                .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

            if (settings == null)
            {
                settings = new TenantSettings
                {
                    TenantId = tenantId
                };
                await _context.TenantSettings.AddAsync(settings, cancellationToken);
            }

            ApplySettingsUpdate(settings, request);

            var auditLog = new TenantAuditLog
            {
                TenantId = tenantId,
                ActorUserId = currentUserId,
                Action = "SETTINGS_UPDATED",
                Details = $"Updated tenant #{tenantId} store settings.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            };
            await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToSettingsDto(settings));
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
            var isSuperAdmin = User.IsInRole("SuperAdministrator");
            var currentUserId = GetCurrentUserId();

            if (!isSuperAdmin)
            {
                var isStoreAdmin = await _context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == currentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return Forbid();
                }
            }

            var settings = await _context.TenantSettings
                .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

            if (settings == null)
            {
                var tenantExists = await _context.Tenants
                    .IgnoreQueryFilters()
                    .AnyAsync(t => t.TenantId == tenantId, cancellationToken);

                if (!tenantExists)
                {
                    return NotFound(new { message = $"Tenant with ID {tenantId} not found." });
                }

                settings = new TenantSettings
                {
                    TenantId = tenantId
                };
                await _context.TenantSettings.AddAsync(settings, cancellationToken);
            }

            ApplySettingsUpdate(settings, request);

            var auditLog = new TenantAuditLog
            {
                TenantId = tenantId,
                ActorUserId = currentUserId,
                Action = "SETTINGS_UPDATED",
                Details = $"Updated tenant #{tenantId} store settings.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            };
            await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToSettingsDto(settings));
        }

        /// <summary>
        /// Checks if a proposed store slug is available or already reserved/taken.
        /// Public endpoint used in real-time onboarding wizard.
        /// </summary>
        [HttpGet("requests/check-slug")]
        [AllowAnonymous]
        public async Task<IActionResult> CheckSlugAvailability([FromQuery] string slug, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(slug))
            {
                return BadRequest(new { available = false, reason = "Slug cannot be empty." });
            }

            var cleanSlug = slug.Trim().ToLowerInvariant();
            if (cleanSlug.Length < 3 || cleanSlug.Length > 50)
            {
                return Ok(new { available = false, slug = cleanSlug, reason = "Slug must be between 3 and 50 characters." });
            }

            var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "admin", "super-admin", "api", "store", "home", "default", "apply", "login", "register", "cart", "checkout", "settings", "status"
            };

            if (reserved.Contains(cleanSlug))
            {
                return Ok(new { available = false, slug = cleanSlug, reason = $"'{cleanSlug}' is a reserved platform keyword." });
            }

            var tenantExists = await _context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == cleanSlug, cancellationToken);

            if (tenantExists)
            {
                return Ok(new { available = false, slug = cleanSlug, reason = $"Store slug '{cleanSlug}' is already claimed by an active store." });
            }

            var pendingRequestExists = await _context.StoreRequests
                .AnyAsync(r => r.DesiredSlug == cleanSlug && (r.Status == StoreRequestStatus.Pending || r.Status == StoreRequestStatus.UnderReview || r.Status == StoreRequestStatus.Approved || r.Status == StoreRequestStatus.InformationRequired), cancellationToken);

            if (pendingRequestExists)
            {
                return Ok(new { available = false, slug = cleanSlug, reason = $"Store slug '{cleanSlug}' has already been claimed by a pending storefront application." });
            }

            return Ok(new { available = true, slug = cleanSlug, message = "Slug is available for registration." });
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
            if (string.IsNullOrWhiteSpace(request.BusinessName) ||
                string.IsNullOrWhiteSpace(request.StoreName) ||
                string.IsNullOrWhiteSpace(request.DesiredSlug) ||
                string.IsNullOrWhiteSpace(request.ContactEmail) ||
                string.IsNullOrWhiteSpace(request.ContactPhone) ||
                string.IsNullOrWhiteSpace(request.OwnerFirstName) ||
                string.IsNullOrWhiteSpace(request.OwnerLastName))
            {
                return BadRequest(new { message = "All required business identity, storefront details, and owner contact fields must be provided." });
            }

            var slug = request.DesiredSlug.Trim().ToLowerInvariant();

            var tenantExists = await _context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == slug, cancellationToken);

            if (tenantExists)
            {
                return BadRequest(new { message = $"Store slug '{slug}' is already taken by an active store." });
            }

            var pendingRequestExists = await _context.StoreRequests
                .AnyAsync(r => r.DesiredSlug == slug && (r.Status == StoreRequestStatus.Pending || r.Status == StoreRequestStatus.UnderReview || r.Status == StoreRequestStatus.Approved || r.Status == StoreRequestStatus.InformationRequired), cancellationToken);

            if (pendingRequestExists)
            {
                return BadRequest(new { message = $"Store slug '{slug}' has already been claimed by another application." });
            }

            var currentUserId = GetCurrentUserId();
            var currentUserEmail = GetCurrentUserEmail();
            var referenceNumber = $"APP-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

            var storeRequest = new StoreRequest
            {
                ReferenceNumber = referenceNumber,
                BusinessName = request.BusinessName.Trim(),
                BusinessCategory = !string.IsNullOrWhiteSpace(request.BusinessCategory) ? request.BusinessCategory.Trim() : "General Apparel",
                TaxIdOrRegistrationNumber = request.TaxIdOrRegistrationNumber?.Trim(),
                BusinessAddress = request.BusinessAddress?.Trim(),
                WebsiteOrSocialUrl = request.WebsiteOrSocialUrl?.Trim(),
                EstimatedInventoryScale = request.EstimatedInventoryScale?.Trim(),
                StoreName = request.StoreName.Trim(),
                DesiredSlug = slug,
                CustomDomain = request.CustomDomain?.Trim().ToLowerInvariant(),
                BusinessDescription = request.BusinessDescription?.Trim(),
                OwnerFirstName = request.OwnerFirstName.Trim(),
                OwnerLastName = request.OwnerLastName.Trim(),
                ContactEmail = request.ContactEmail.Trim(),
                ContactPhone = request.ContactPhone.Trim(),
                RequesterUserId = currentUserId > 0 ? currentUserId : (request.RequesterUserId > 0 ? request.RequesterUserId : null),
                RequesterEmail = !string.IsNullOrWhiteSpace(currentUserEmail) && currentUserEmail != "unknown@stylethread.com" ? currentUserEmail : request.ContactEmail.Trim(),
                Status = StoreRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            await _context.StoreRequests.AddAsync(storeRequest, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return CreatedAtAction(nameof(GetStoreRequestById), new { id = storeRequest.StoreRequestId }, MapToStoreRequestDto(storeRequest));
        }

        /// <summary>
        /// Public endpoint to check the live status of an onboarding application.
        /// </summary>
        [HttpGet("requests/status")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(StoreApplicationStatusDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetApplicationStatus([FromQuery] string referenceNumber, [FromQuery] string email, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(referenceNumber) || string.IsNullOrWhiteSpace(email))
            {
                return BadRequest(new { message = "Both Reference Number and Contact Email are required to query application status." });
            }

            var cleanRef = referenceNumber.Trim().ToUpperInvariant();
            var cleanEmail = email.Trim().ToLowerInvariant();

            var req = await _context.StoreRequests
                .Include(r => r.CreatedTenant)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.ReferenceNumber == cleanRef && r.ContactEmail.ToLower() == cleanEmail, cancellationToken);

            if (req == null)
            {
                return NotFound(new { message = $"No application found matching reference '{cleanRef}' and email '{cleanEmail}'." });
            }

            var statusDto = new StoreApplicationStatusDto
            {
                ReferenceNumber = req.ReferenceNumber ?? string.Empty,
                StoreName = req.StoreName ?? string.Empty,
                DesiredSlug = req.DesiredSlug ?? string.Empty,
                BusinessName = req.BusinessName ?? string.Empty,
                BusinessCategory = req.BusinessCategory ?? string.Empty,
                Status = req.Status,
                InquiryNotes = req.InquiryNotes,
                RejectionReason = req.RejectionReason,
                AdminNotes = req.AdminNotes,
                CreatedAt = req.CreatedAt,
                ReviewedAt = req.ReviewedAt,
                ResubmittedAt = req.ResubmittedAt,
                CreatedTenantSlug = req.CreatedTenant?.Slug,
                CustomDomain = req.CustomDomain
            };

            return Ok(statusDto);
        }

        /// <summary>
        /// Public endpoint for an applicant to provide requested details and resubmit an application.
        /// </summary>
        [HttpPut("requests/{referenceNumber}/resubmit")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(StoreApplicationStatusDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ResubmitApplication(string referenceNumber, [FromBody] ResubmitStoreRequestDto request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(referenceNumber) || string.IsNullOrWhiteSpace(request.ContactEmail))
            {
                return BadRequest(new { message = "Reference number and contact email are required." });
            }

            var cleanRef = referenceNumber.Trim().ToUpperInvariant();
            var cleanEmail = request.ContactEmail.Trim().ToLowerInvariant();

            var req = await _context.StoreRequests
                .Include(r => r.CreatedTenant)
                .FirstOrDefaultAsync(r => r.ReferenceNumber == cleanRef && r.ContactEmail.ToLower() == cleanEmail, cancellationToken);

            if (req == null)
            {
                return NotFound(new { message = "Application not found or contact email does not match." });
            }

            if (req.Status != StoreRequestStatus.InformationRequired && req.Status != StoreRequestStatus.Pending)
            {
                return BadRequest(new { message = $"Application is currently {req.Status} and cannot be modified." });
            }

            if (!string.IsNullOrWhiteSpace(request.BusinessName)) req.BusinessName = request.BusinessName.Trim();
            if (!string.IsNullOrWhiteSpace(request.BusinessCategory)) req.BusinessCategory = request.BusinessCategory.Trim();
            if (request.TaxIdOrRegistrationNumber != null) req.TaxIdOrRegistrationNumber = request.TaxIdOrRegistrationNumber.Trim();
            if (request.BusinessAddress != null) req.BusinessAddress = request.BusinessAddress.Trim();
            if (request.WebsiteOrSocialUrl != null) req.WebsiteOrSocialUrl = request.WebsiteOrSocialUrl.Trim();
            if (request.EstimatedInventoryScale != null) req.EstimatedInventoryScale = request.EstimatedInventoryScale.Trim();
            if (!string.IsNullOrWhiteSpace(request.StoreName)) req.StoreName = request.StoreName.Trim();
            if (request.CustomDomain != null) req.CustomDomain = request.CustomDomain.Trim().ToLowerInvariant();
            if (request.BusinessDescription != null) req.BusinessDescription = request.BusinessDescription.Trim();
            if (!string.IsNullOrWhiteSpace(request.OwnerFirstName)) req.OwnerFirstName = request.OwnerFirstName.Trim();
            if (!string.IsNullOrWhiteSpace(request.OwnerLastName)) req.OwnerLastName = request.OwnerLastName.Trim();
            if (!string.IsNullOrWhiteSpace(request.ContactPhone)) req.ContactPhone = request.ContactPhone.Trim();

            if (!string.IsNullOrWhiteSpace(request.ApplicantNotes))
            {
                req.AdminNotes = string.IsNullOrWhiteSpace(req.AdminNotes)
                    ? $"[Applicant Resubmission {DateTime.UtcNow:g}]: {request.ApplicantNotes.Trim()}"
                    : $"{req.AdminNotes}\n\n[Applicant Resubmission {DateTime.UtcNow:g}]: {request.ApplicantNotes.Trim()}";
            }

            req.Status = StoreRequestStatus.UnderReview;
            req.ResubmittedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(new StoreApplicationStatusDto
            {
                ReferenceNumber = req.ReferenceNumber,
                StoreName = req.StoreName,
                DesiredSlug = req.DesiredSlug,
                BusinessName = req.BusinessName,
                BusinessCategory = req.BusinessCategory,
                Status = req.Status,
                InquiryNotes = req.InquiryNotes,
                RejectionReason = req.RejectionReason,
                AdminNotes = req.AdminNotes,
                CreatedAt = req.CreatedAt,
                ReviewedAt = req.ReviewedAt,
                ResubmittedAt = req.ResubmittedAt,
                CreatedTenantSlug = req.CreatedTenant?.Slug,
                CustomDomain = req.CustomDomain
            });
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
            var userId = GetCurrentUserId();
            var isSuperAdmin = User.IsInRole("SuperAdministrator");

            IQueryable<StoreRequest> query = _context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .Include(r => r.RequesterUser)
                .AsNoTracking();

            if (!isSuperAdmin)
            {
                query = query.Where(r => r.RequesterUserId == userId);
            }

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<StoreRequestStatus>(status, true, out var parsedStatus))
            {
                query = query.Where(r => r.Status == parsedStatus);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(r => (r.StoreName != null && r.StoreName.ToLower().Contains(term)) ||
                                         (r.DesiredSlug != null && r.DesiredSlug.ToLower().Contains(term)) ||
                                         (r.ReferenceNumber != null && r.ReferenceNumber.ToLower().Contains(term)) ||
                                         (r.BusinessName != null && r.BusinessName.ToLower().Contains(term)) ||
                                         (r.ContactEmail != null && r.ContactEmail.ToLower().Contains(term)));
            }

            var requests = await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(cancellationToken);

            return Ok(requests.Select(MapToStoreRequestDto));
        }

        /// <summary>
        /// Retrieves a single store application by ID.
        /// </summary>
        [HttpGet("requests/{id:int}")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStoreRequestById(int id, CancellationToken cancellationToken)
        {
            var isSuperAdmin = User.IsInRole("SuperAdministrator");
            var userId = GetCurrentUserId();

            var req = await _context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .Include(r => r.RequesterUser)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);

            if (req == null)
            {
                return NotFound(new { message = $"Store request #{id} not found." });
            }

            if (!isSuperAdmin && req.RequesterUserId != userId)
            {
                return Forbid();
            }

            return Ok(MapToStoreRequestDto(req));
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
            var storeRequest = await _context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);

            if (storeRequest == null)
            {
                return NotFound(new { message = $"Store request #{id} not found." });
            }

            if (string.IsNullOrWhiteSpace(reviewDto.InquiryNotes))
            {
                return BadRequest(new { message = "Inquiry notes detailing the information required must be provided." });
            }

            var reviewerId = GetCurrentUserId();
            storeRequest.Status = StoreRequestStatus.InformationRequired;
            storeRequest.InquiryNotes = reviewDto.InquiryNotes.Trim();
            if (!string.IsNullOrWhiteSpace(reviewDto.AdminNotes))
            {
                storeRequest.AdminNotes = reviewDto.AdminNotes.Trim();
            }
            storeRequest.ReviewedAt = DateTime.UtcNow;
            storeRequest.ReviewedByUserId = reviewerId;

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToStoreRequestDto(storeRequest));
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
            var storeRequest = await _context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);

            if (storeRequest == null)
            {
                return NotFound(new { message = $"Store request #{id} not found." });
            }

            if (storeRequest.Status == StoreRequestStatus.Approved && storeRequest.CreatedTenantId.HasValue)
            {
                return BadRequest(new { message = $"Store request #{id} has already been approved." });
            }

            var rawSlug = !string.IsNullOrWhiteSpace(storeRequest.DesiredSlug)
                ? storeRequest.DesiredSlug
                : "store-" + storeRequest.StoreRequestId;
            var slug = rawSlug.Trim().ToLowerInvariant();
            var slugExists = await _context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == slug && t.TenantId != (storeRequest.CreatedTenantId ?? 0), cancellationToken);

            if (slugExists)
            {
                return BadRequest(new { message = $"Tenant slug '{slug}' is already taken by another store." });
            }

            var reviewerId = GetCurrentUserId();

            // Determine admin assignment if supplied in reviewDto
            Domain.Entities.Customer? adminUser = null;
            if (reviewDto?.CreateNewAdmin == true && !string.IsNullOrWhiteSpace(reviewDto.AdminEmail))
            {
                var email = reviewDto.AdminEmail.Trim().ToLowerInvariant();
                adminUser = await _context.Customer.FirstOrDefaultAsync(c => c.Email == email, cancellationToken);
                if (adminUser == null && _userManager != null)
                {
                    var newCustomer = new Domain.Entities.Customer
                    {
                        UserName = email,
                        Email = email,
                        FirstName = !string.IsNullOrWhiteSpace(reviewDto.AdminFirstName) ? reviewDto.AdminFirstName.Trim() : (storeRequest.OwnerFirstName ?? "Store"),
                        LastName = !string.IsNullOrWhiteSpace(reviewDto.AdminLastName) ? reviewDto.AdminLastName.Trim() : (storeRequest.OwnerLastName ?? "Admin"),
                        Address = !string.IsNullOrWhiteSpace(storeRequest.BusinessAddress) ? storeRequest.BusinessAddress : "Store HQ",
                        EmailConfirmed = true
                    };
                    var pw = !string.IsNullOrWhiteSpace(reviewDto.AdminPassword) ? reviewDto.AdminPassword : "StoreAdmin@123!";
                    var createRes = await _userManager.CreateAsync(newCustomer, pw);
                    if (!createRes.Succeeded)
                    {
                        var errors = string.Join("; ", createRes.Errors.Select(e => e.Description));
                        return BadRequest(new { message = $"Failed to create admin user: {errors}" });
                    }
                    try { await _userManager.AddToRoleAsync(newCustomer, "Administrator"); } catch { }
                    try { await _userManager.AddToRoleAsync(newCustomer, "StoreAdmin"); } catch { }
                    adminUser = newCustomer;
                }
            }
            else if (reviewDto?.AssignAdminUserId.GetValueOrDefault() > 0)
            {
                adminUser = await _context.Customer.FirstOrDefaultAsync(c => c.Id == reviewDto.AssignAdminUserId!.Value, cancellationToken);
            }
            else if (storeRequest.RequesterUserId.GetValueOrDefault() > 0)
            {
                adminUser = await _context.Customer.FirstOrDefaultAsync(c => c.Id == storeRequest.RequesterUserId!.Value, cancellationToken);
            }

            var hasAssignedAdmin = adminUser != null;

            Tenant? tenant = null;
            if (storeRequest.CreatedTenantId.HasValue)
            {
                tenant = await _context.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .FirstOrDefaultAsync(t => t.TenantId == storeRequest.CreatedTenantId.Value, cancellationToken);
            }

            if (tenant == null)
            {
                tenant = new Tenant
                {
                    Slug = slug,
                    StoreName = !string.IsNullOrWhiteSpace(storeRequest.StoreName)
                        ? storeRequest.StoreName
                        : (!string.IsNullOrWhiteSpace(storeRequest.BusinessName) ? storeRequest.BusinessName : "Storefront"),
                    CustomDomain = storeRequest.CustomDomain,
                    OwnerCustomerId = adminUser?.Id,
                    Status = hasAssignedAdmin ? TenantStatus.Active : TenantStatus.SetupPending,
                    CreatedAt = DateTime.UtcNow,
                    ActivatedAt = hasAssignedAdmin ? DateTime.UtcNow : null,
                    SourceApplicationId = storeRequest.StoreRequestId
                };

                await _context.Tenants.AddAsync(tenant, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                var settings = new TenantSettings
                {
                    TenantId = tenant.TenantId,
                    PrimaryColor = "#111827",
                    AccentColor = "#1d4ed8",
                    BackgroundColor = "#f8f9fb",
                    Currency = "INR",
                    FreeShippingThreshold = 500m,
                    DefaultShippingFee = 50m,
                    TaxPercentage = 18m,
                    SupportEmail = storeRequest.ContactEmail,
                    SupportPhone = storeRequest.ContactPhone
                };

                await _context.TenantSettings.AddAsync(settings, cancellationToken);
                tenant.Settings = settings;
            }
            else
            {
                if (hasAssignedAdmin)
                {
                    tenant.Status = TenantStatus.Active;
                    tenant.ActivatedAt ??= DateTime.UtcNow;
                    tenant.OwnerCustomerId = adminUser?.Id;
                }
            }

            // Update store request status
            storeRequest.Status = StoreRequestStatus.Approved;
            storeRequest.AdminNotes = reviewDto?.AdminNotes ?? reviewDto?.Notes ?? "Approved by Super Administrator.";
            storeRequest.CreatedTenantId = tenant.TenantId;
            storeRequest.ReviewedAt = DateTime.UtcNow;
            storeRequest.ReviewedByUserId = reviewerId;

            if (adminUser != null)
            {
                storeRequest.AssignedAdminUserId = adminUser.Id;
                storeRequest.AssignedAdminUser = adminUser;

                var existingMembership = await _context.TenantUserMemberships
                    .FirstOrDefaultAsync(m => m.TenantId == tenant.TenantId && m.UserId == adminUser.Id && m.Role == "StoreAdmin", cancellationToken);

                if (existingMembership == null)
                {
                    var membership = new TenantUserMembership
                    {
                        TenantId = tenant.TenantId,
                        UserId = adminUser.Id,
                        Role = "StoreAdmin",
                        Status = MembershipStatus.Active,
                        AssignedAt = DateTime.UtcNow,
                        AssignedByUserId = reviewerId
                    };
                    await _context.TenantUserMemberships.AddAsync(membership, cancellationToken);
                }
                else
                {
                    existingMembership.Status = MembershipStatus.Active;
                    existingMembership.RevokedAt = null;
                }
            }

            var auditLog = new TenantAuditLog
            {
                TenantId = tenant.TenantId,
                ActorUserId = reviewerId,
                Action = "STORE_APPROVED",
                Details = $"Store '{tenant.StoreName}' (Slug: {tenant.Slug}) approved by Super Admin. Status: {tenant.Status}. Assigned Admin: {adminUser?.Email ?? "None"}.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            };
            await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            storeRequest.CreatedTenant = tenant;
            return Ok(MapToStoreRequestDto(storeRequest));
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
            var storeRequest = await _context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);

            if (storeRequest == null)
            {
                return NotFound(new { message = $"Store application #{id} not found." });
            }

            if (!storeRequest.CreatedTenantId.HasValue)
            {
                return BadRequest(new { message = "Store application has not yet been approved or provisioned." });
            }

            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == storeRequest.CreatedTenantId.Value, cancellationToken);

            if (tenant == null)
            {
                return NotFound(new { message = $"Tenant #{storeRequest.CreatedTenantId} not found." });
            }

            Domain.Entities.Customer? targetUser = null;
            var reviewerId = GetCurrentUserId();

            if (request.CreateNew && !string.IsNullOrWhiteSpace(request.Email))
            {
                var email = request.Email.Trim().ToLowerInvariant();
                targetUser = await _context.Customer.FirstOrDefaultAsync(c => c.Email == email, cancellationToken);
                if (targetUser == null && _userManager != null)
                {
                    targetUser = new Domain.Entities.Customer
                    {
                        UserName = email,
                        Email = email,
                        FirstName = !string.IsNullOrWhiteSpace(request.FirstName) ? request.FirstName.Trim() : storeRequest.OwnerFirstName,
                        LastName = !string.IsNullOrWhiteSpace(request.LastName) ? request.LastName.Trim() : storeRequest.OwnerLastName,
                        Address = !string.IsNullOrWhiteSpace(storeRequest.BusinessAddress) ? storeRequest.BusinessAddress : "Store HQ",
                        EmailConfirmed = true
                    };
                    var pw = !string.IsNullOrWhiteSpace(request.Password) ? request.Password : "StoreAdmin@123!";
                    var result = await _userManager.CreateAsync(targetUser, pw);
                    if (!result.Succeeded)
                    {
                        var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                        return BadRequest(new { message = $"Could not create StoreAdmin account: {errors}" });
                    }
                    try { await _userManager.AddToRoleAsync(targetUser, "Administrator"); } catch { }
                    try { await _userManager.AddToRoleAsync(targetUser, "StoreAdmin"); } catch { }
                }
            }
            else if (request.UserId.HasValue && request.UserId.Value > 0)
            {
                targetUser = await _context.Customer.FirstOrDefaultAsync(c => c.Id == request.UserId.Value, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(request.Email))
            {
                targetUser = await _context.Customer.FirstOrDefaultAsync(c => c.Email == request.Email.Trim().ToLowerInvariant(), cancellationToken);
            }

            if (targetUser == null)
            {
                return BadRequest(new { message = "Valid target administrator user must be provided." });
            }

            var membership = await _context.TenantUserMemberships
                .FirstOrDefaultAsync(m => m.TenantId == tenant.TenantId && m.UserId == targetUser.Id && m.Role == "StoreAdmin", cancellationToken);

            if (membership == null)
            {
                membership = new TenantUserMembership
                {
                    TenantId = tenant.TenantId,
                    UserId = targetUser.Id,
                    Role = "StoreAdmin",
                    Status = MembershipStatus.Active,
                    AssignedAt = DateTime.UtcNow,
                    AssignedByUserId = reviewerId
                };
                await _context.TenantUserMemberships.AddAsync(membership, cancellationToken);
            }
            else
            {
                membership.Status = MembershipStatus.Active;
                membership.RevokedAt = null;
                membership.AssignedAt = DateTime.UtcNow;
                membership.AssignedByUserId = reviewerId;
            }

            // Transition tenant to Active
            tenant.Status = TenantStatus.Active;
            tenant.ActivatedAt ??= DateTime.UtcNow;
            tenant.OwnerCustomerId = targetUser.Id;

            // Link to store request
            storeRequest.AssignedAdminUserId = targetUser.Id;
            storeRequest.AssignedAdminUser = targetUser;

            var auditLog = new TenantAuditLog
            {
                TenantId = tenant.TenantId,
                ActorUserId = reviewerId,
                Action = "STORE_ADMIN_ASSIGNED",
                Details = $"Assigned admin '{targetUser.Email}' (ID: {targetUser.Id}) to store '{tenant.StoreName}'. Tenant transitioned to Active.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            };
            await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToStoreRequestDto(storeRequest));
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
            var storeRequest = await _context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);

            if (storeRequest == null)
            {
                return NotFound(new { message = $"Store request with ID {id} not found." });
            }

            var reviewerId = GetCurrentUserId();

            storeRequest.Status = StoreRequestStatus.Rejected;
            storeRequest.RejectionReason = reviewDto?.RejectionReason ?? reviewDto?.AdminNotes ?? reviewDto?.Notes ?? "Rejected by Super Administrator.";
            storeRequest.AdminNotes = reviewDto?.AdminNotes ?? reviewDto?.Notes;
            storeRequest.ReviewedAt = DateTime.UtcNow;
            storeRequest.ReviewedByUserId = reviewerId;

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToStoreRequestDto(storeRequest));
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
            var users = await _context.Customer
                .Include(u => u.TenantMemberships)
                    .ThenInclude(m => m.Tenant)
                .AsNoTracking()
                .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToListAsync(cancellationToken);

            var dtos = users.Select(u => new EligibleAdminDto
            {
                UserId = u.Id,
                Email = u.Email ?? string.Empty,
                FirstName = u.FirstName,
                LastName = u.LastName ?? string.Empty,
                Roles = u.TenantMemberships.Select(m => m.Role).Distinct().ToList(),
                AssignedStores = u.TenantMemberships.Where(m => m.Tenant != null).Select(m => m.Tenant!.StoreName).Distinct().ToList()
            });

            return Ok(dtos);
        }

        /// <summary>
        /// Retrieves all memberships (Admins, Sellers, Customers) for a specific tenant.
        /// </summary>
        [HttpGet("{tenantId:int}/memberships")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(IEnumerable<TenantMembershipDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetTenantMemberships(int tenantId, CancellationToken cancellationToken)
        {
            var isSuperAdmin = User.IsInRole("SuperAdministrator");
            var currentUserId = GetCurrentUserId();

            if (!isSuperAdmin)
            {
                var isStoreAdmin = await _context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == currentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return Forbid();
                }
            }

            var memberships = await _context.TenantUserMemberships
                .Where(m => m.TenantId == tenantId)
                .Include(m => m.Tenant)
                .Include(m => m.User)
                .Include(m => m.AssignedByUser)
                .OrderBy(m => m.Role)
                .ThenBy(m => m.User.FirstName)
                .ToListAsync(cancellationToken);

            var dtos = memberships.Select(m => new TenantMembershipDto
            {
                TenantUserMembershipId = m.TenantUserMembershipId,
                TenantId = m.TenantId,
                TenantSlug = m.Tenant.Slug,
                StoreName = m.Tenant.StoreName,
                UserId = m.UserId,
                Email = m.User.Email ?? string.Empty,
                FirstName = m.User.FirstName,
                LastName = m.User.LastName,
                Role = m.Role,
                Status = m.Status.ToString(),
                AssignedAt = m.AssignedAt,
                AssignedByUserId = m.AssignedByUserId,
                AssignedByEmail = m.AssignedByUser?.Email
            });

            return Ok(dtos);
        }

        /// <summary>
        /// Assigns or updates a user's role (StoreAdmin, StoreSeller, StoreCustomer) within a tenant.
        /// </summary>
        [HttpPost("{tenantId:int}/assign-role")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(TenantMembershipDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> AssignStoreRole(int tenantId, [FromBody] StoreAssignRoleDto request, CancellationToken cancellationToken)
        {
            var isSuperAdmin = User.IsInRole("SuperAdministrator");
            var currentUserId = GetCurrentUserId();

            if (!isSuperAdmin)
            {
                var isStoreAdmin = await _context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == currentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return Forbid();
                }
            }

            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);

            if (tenant == null)
            {
                return NotFound(new { message = $"Tenant #{tenantId} not found." });
            }

            Domain.Entities.Customer? targetUser = null;
            if (request.UserId.HasValue && request.UserId.Value > 0)
            {
                targetUser = await _context.Customer.FirstOrDefaultAsync(c => c.Id == request.UserId.Value, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(request.Email))
            {
                targetUser = await _context.Customer.FirstOrDefaultAsync(c => c.Email == request.Email.Trim(), cancellationToken);
            }

            if (targetUser == null)
            {
                return NotFound(new { message = "Target user not found." });
            }

            var membership = await _context.TenantUserMemberships
                .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == targetUser.Id && m.Role == request.Role, cancellationToken);

            if (membership == null)
            {
                membership = new TenantUserMembership
                {
                    TenantId = tenantId,
                    UserId = targetUser.Id,
                    Role = request.Role,
                    Status = MembershipStatus.Active,
                    AssignedAt = DateTime.UtcNow,
                    AssignedByUserId = currentUserId
                };
                await _context.TenantUserMemberships.AddAsync(membership, cancellationToken);
            }
            else
            {
                membership.Status = MembershipStatus.Active;
                membership.RevokedAt = null;
                membership.AssignedAt = DateTime.UtcNow;
                membership.AssignedByUserId = currentUserId;
            }

            var auditLog = new TenantAuditLog
            {
                TenantId = tenantId,
                ActorUserId = currentUserId,
                Action = "ROLE_ASSIGNED",
                Details = $"Assigned role '{request.Role}' to user '{targetUser.Email}' (ID: {targetUser.Id}) for store '{tenant.StoreName}'.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            };
            await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(new TenantMembershipDto
            {
                TenantUserMembershipId = membership.TenantUserMembershipId,
                TenantId = tenantId,
                TenantSlug = tenant.Slug,
                StoreName = tenant.StoreName,
                UserId = targetUser.Id,
                Email = targetUser.Email ?? string.Empty,
                FirstName = targetUser.FirstName,
                LastName = targetUser.LastName,
                Role = membership.Role,
                Status = membership.Status.ToString(),
                AssignedAt = membership.AssignedAt,
                AssignedByUserId = currentUserId
            });
        }

        /// <summary>
        /// Revokes a user's role within a tenant.
        /// </summary>
        [HttpPost("{tenantId:int}/revoke-role")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> RevokeStoreRole(int tenantId, [FromBody] StoreAssignRoleDto request, CancellationToken cancellationToken)
        {
            var isSuperAdmin = User.IsInRole("SuperAdministrator");
            var currentUserId = GetCurrentUserId();

            if (!isSuperAdmin)
            {
                var isStoreAdmin = await _context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == currentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return Forbid();
                }
            }

            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);

            if (tenant == null)
            {
                return NotFound(new { message = $"Tenant #{tenantId} not found." });
            }

            Domain.Entities.Customer? targetUser = null;
            if (request.UserId.HasValue && request.UserId.Value > 0)
            {
                targetUser = await _context.Customer.FirstOrDefaultAsync(c => c.Id == request.UserId.Value, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(request.Email))
            {
                targetUser = await _context.Customer.FirstOrDefaultAsync(c => c.Email == request.Email.Trim(), cancellationToken);
            }

            if (targetUser == null)
            {
                return NotFound(new { message = "Target user not found." });
            }

            var membership = await _context.TenantUserMemberships
                .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == targetUser.Id && m.Role == request.Role, cancellationToken);

            if (membership == null)
            {
                return NotFound(new { message = $"Active membership with role '{request.Role}' not found for user." });
            }

            membership.Status = MembershipStatus.Revoked;
            membership.RevokedAt = DateTime.UtcNow;

            var auditLog = new TenantAuditLog
            {
                TenantId = tenantId,
                ActorUserId = currentUserId,
                Action = "ROLE_REVOKED",
                Details = $"Revoked role '{request.Role}' from user '{targetUser.Email}' (ID: {targetUser.Id}) for store '{tenant.StoreName}'.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            };
            await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(new { success = true, message = $"Role '{request.Role}' revoked from user '{targetUser.Email}'." });
        }

        /// <summary>
        /// Retrieves tenant audit log history for Super Administrator.
        /// </summary>
        [HttpGet("audit-logs")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(IEnumerable<TenantAuditLogDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllAuditLogs(CancellationToken cancellationToken)
        {
            var logs = await _context.TenantAuditLogs
                .Include(l => l.Tenant)
                .Include(l => l.ActorUser)
                .OrderByDescending(l => l.CreatedAt)
                .Take(100)
                .ToListAsync(cancellationToken);

            var dtos = logs.Select(l => new TenantAuditLogDto
            {
                AuditLogId = l.AuditLogId,
                TenantId = l.TenantId,
                TenantSlug = l.Tenant?.Slug ?? string.Empty,
                ActorUserId = l.ActorUserId,
                ActorEmail = l.ActorUser?.Email ?? string.Empty,
                Action = l.Action,
                Details = l.Details,
                IpAddress = l.IpAddress,
                CreatedAt = l.CreatedAt
            });

            return Ok(dtos);
        }

        /// <summary>
        /// Retrieves audit logs for a specific tenant.
        /// </summary>
        [HttpGet("{tenantId:int}/audit-logs")]
        [Authorize(Roles = "SuperAdministrator,Administrator,StoreAdmin")]
        [ProducesResponseType(typeof(IEnumerable<TenantAuditLogDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetTenantAuditLogs(int tenantId, CancellationToken cancellationToken)
        {
            var isSuperAdmin = User.IsInRole("SuperAdministrator");
            var currentUserId = GetCurrentUserId();

            if (!isSuperAdmin)
            {
                var isStoreAdmin = await _context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == currentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return Forbid();
                }
            }

            var logs = await _context.TenantAuditLogs
                .Where(l => l.TenantId == tenantId)
                .Include(l => l.Tenant)
                .Include(l => l.ActorUser)
                .OrderByDescending(l => l.CreatedAt)
                .Take(100)
                .ToListAsync(cancellationToken);

            var dtos = logs.Select(l => new TenantAuditLogDto
            {
                AuditLogId = l.AuditLogId,
                TenantId = l.TenantId,
                TenantSlug = l.Tenant?.Slug ?? string.Empty,
                ActorUserId = l.ActorUserId,
                ActorEmail = l.ActorUser?.Email ?? string.Empty,
                Action = l.Action,
                Details = l.Details,
                IpAddress = l.IpAddress,
                CreatedAt = l.CreatedAt
            });

            return Ok(dtos);
        }

        private static void ApplySettingsUpdate(TenantSettings settings, UpdateTenantSettingsDto request)
        {
            if (request.LogoUrl != null) settings.LogoUrl = request.LogoUrl;
            if (request.FaviconUrl != null) settings.FaviconUrl = request.FaviconUrl;
            if (!string.IsNullOrWhiteSpace(request.PrimaryColor)) settings.PrimaryColor = request.PrimaryColor;
            if (!string.IsNullOrWhiteSpace(request.AccentColor)) settings.AccentColor = request.AccentColor;
            if (!string.IsNullOrWhiteSpace(request.BackgroundColor)) settings.BackgroundColor = request.BackgroundColor;
            if (request.BannerImageUrl != null) settings.BannerImageUrl = request.BannerImageUrl;
            if (request.HeroTitle != null) settings.HeroTitle = request.HeroTitle;
            if (request.HeroSubtitle != null) settings.HeroSubtitle = request.HeroSubtitle;
            if (request.SupportEmail != null) settings.SupportEmail = request.SupportEmail;
            if (request.SupportPhone != null) settings.SupportPhone = request.SupportPhone;
            if (request.InstagramUrl != null) settings.InstagramUrl = request.InstagramUrl;
            if (request.FacebookUrl != null) settings.FacebookUrl = request.FacebookUrl;
            if (request.RazorpayKeyId != null) settings.RazorpayKeyId = request.RazorpayKeyId;
            if (request.RazorpayKeySecret != null) settings.RazorpayKeySecret = request.RazorpayKeySecret;
            if (!string.IsNullOrWhiteSpace(request.Currency)) settings.Currency = request.Currency;
            if (request.FreeShippingThreshold.HasValue) settings.FreeShippingThreshold = request.FreeShippingThreshold.Value;
            if (request.DefaultShippingFee.HasValue) settings.DefaultShippingFee = request.DefaultShippingFee.Value;
            if (request.TaxPercentage.HasValue) settings.TaxPercentage = request.TaxPercentage.Value;
        }

        private static TenantDto MapToDto(Tenant tenant)
        {
            return new TenantDto
            {
                TenantId = tenant.TenantId,
                Slug = tenant.Slug,
                StoreName = tenant.StoreName,
                CustomDomain = tenant.CustomDomain,
                OwnerCustomerId = tenant.OwnerCustomerId,
                Status = tenant.Status,
                CreatedAt = tenant.CreatedAt,
                ActivatedAt = tenant.ActivatedAt,
                SuspendedAt = tenant.SuspendedAt,
                SuspensionReason = tenant.SuspensionReason,
                SourceApplicationId = tenant.SourceApplicationId,
                Settings = tenant.Settings != null ? MapToSettingsDto(tenant.Settings) : null
            };
        }

        private static TenantSettingsDto MapToSettingsDto(TenantSettings settings)
        {
            return new TenantSettingsDto
            {
                TenantSettingsId = settings.TenantSettingsId,
                TenantId = settings.TenantId,
                LogoUrl = settings.LogoUrl,
                FaviconUrl = settings.FaviconUrl,
                PrimaryColor = settings.PrimaryColor,
                AccentColor = settings.AccentColor,
                BackgroundColor = settings.BackgroundColor,
                BannerImageUrl = settings.BannerImageUrl,
                HeroTitle = settings.HeroTitle,
                HeroSubtitle = settings.HeroSubtitle,
                SupportEmail = settings.SupportEmail,
                SupportPhone = settings.SupportPhone,
                InstagramUrl = settings.InstagramUrl,
                FacebookUrl = settings.FacebookUrl,
                RazorpayKeyId = settings.RazorpayKeyId,
                Currency = settings.Currency,
                FreeShippingThreshold = settings.FreeShippingThreshold,
                DefaultShippingFee = settings.DefaultShippingFee,
                TaxPercentage = settings.TaxPercentage
            };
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
                   ?? "unknown@stylethread.com";
        }

        private static StoreRequestDto MapToStoreRequestDto(StoreRequest req)
        {
            return new StoreRequestDto
            {
                StoreRequestId = req.StoreRequestId,
                ReferenceNumber = req.ReferenceNumber ?? string.Empty,
                BusinessName = req.BusinessName ?? string.Empty,
                BusinessCategory = req.BusinessCategory ?? string.Empty,
                TaxIdOrRegistrationNumber = req.TaxIdOrRegistrationNumber,
                BusinessAddress = req.BusinessAddress,
                WebsiteOrSocialUrl = req.WebsiteOrSocialUrl,
                EstimatedInventoryScale = req.EstimatedInventoryScale,
                StoreName = req.StoreName ?? string.Empty,
                DesiredSlug = req.DesiredSlug ?? string.Empty,
                CustomDomain = req.CustomDomain,
                BusinessDescription = req.BusinessDescription,
                OwnerFirstName = req.OwnerFirstName ?? string.Empty,
                OwnerLastName = req.OwnerLastName ?? string.Empty,
                ContactEmail = req.ContactEmail ?? string.Empty,
                ContactPhone = req.ContactPhone ?? string.Empty,
                RequesterUserId = req.RequesterUserId,
                RequesterEmail = req.RequesterEmail ?? string.Empty,
                Status = req.Status,
                AdminNotes = req.AdminNotes,
                InquiryNotes = req.InquiryNotes,
                RejectionReason = req.RejectionReason,
                CreatedTenantId = req.CreatedTenantId,
                CreatedTenantSlug = req.CreatedTenant?.Slug,
                AssignedAdminUserId = req.AssignedAdminUserId,
                AssignedAdminEmail = req.AssignedAdminUser?.Email,
                CreatedAt = req.CreatedAt,
                ReviewedAt = req.ReviewedAt,
                ReviewedByUserId = req.ReviewedByUserId,
                ResubmittedAt = req.ResubmittedAt
            };
        }
    }
}
