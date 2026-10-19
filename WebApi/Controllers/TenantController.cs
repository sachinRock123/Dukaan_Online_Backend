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

namespace WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TenantController : ControllerBase
    {
        private readonly IApplicationDbcontext _context;
        private readonly ITenantContext _tenantContext;

        public TenantController(IApplicationDbcontext context, ITenantContext tenantContext)
        {
            _context = context;
            _tenantContext = tenantContext;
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
        /// </summary>
        [HttpPut("settings")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(TenantSettingsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateCurrentTenantSettings([FromBody] UpdateTenantSettingsDto request, CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.CurrentTenantId ?? 1;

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
            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToSettingsDto(settings));
        }

        /// <summary>
        /// Updates settings for a specific tenant by tenant ID.
        /// Accessible by SuperAdministrator and Administrator (Platform Admin).
        /// </summary>
        [HttpPut("{tenantId:int}/settings")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(TenantSettingsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateTenantSettings(int tenantId, [FromBody] UpdateTenantSettingsDto request, CancellationToken cancellationToken)
        {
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
            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToSettingsDto(settings));
        }

        /// <summary>
        /// Submits a request for a new store to be reviewed and approved by Super Admin.
        /// Accessible by Platform Admins (Administrator).
        /// </summary>
        [HttpPost("request-store")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> SubmitStoreRequest([FromBody] CreateStoreRequestDto request, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var userEmail = GetCurrentUserEmail();

            var slug = request.DesiredSlug.Trim().ToLowerInvariant();
            var slugExists = await _context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == slug, cancellationToken);

            if (slugExists)
            {
                return BadRequest(new { message = $"Store slug '{slug}' is already in use by an active store." });
            }

            var storeRequest = new StoreRequest
            {
                StoreName = request.StoreName.Trim(),
                DesiredSlug = slug,
                BusinessDescription = request.BusinessDescription?.Trim(),
                ContactEmail = !string.IsNullOrWhiteSpace(request.ContactEmail) ? request.ContactEmail.Trim() : userEmail,
                ContactPhone = request.ContactPhone?.Trim(),
                RequesterUserId = userId,
                RequesterEmail = userEmail,
                Status = StoreRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            await _context.StoreRequests.AddAsync(storeRequest, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return CreatedAtAction(nameof(GetStoreRequests), new { id = storeRequest.StoreRequestId }, MapToStoreRequestDto(storeRequest));
        }

        /// <summary>
        /// Lists store access requests.
        /// SuperAdministrator sees all requests; Administrator sees only their own submitted requests.
        /// </summary>
        [HttpGet("requests")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(IEnumerable<StoreRequestDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStoreRequests(CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var isSuperAdmin = User.IsInRole("SuperAdministrator");

            IQueryable<StoreRequest> query = _context.StoreRequests.AsNoTracking();

            if (!isSuperAdmin)
            {
                query = query.Where(r => r.RequesterUserId == userId);
            }

            var requests = await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(cancellationToken);

            return Ok(requests.Select(MapToStoreRequestDto));
        }

        /// <summary>
        /// Approves a store request and automatically provisions the new tenant and default settings.
        /// Restricted to SuperAdministrator.
        /// </summary>
        [HttpPost("requests/{id:int}/approve")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ApproveStoreRequest(int id, [FromBody] ReviewStoreRequestDto? reviewDto, CancellationToken cancellationToken)
        {
            var storeRequest = await _context.StoreRequests.FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);
            if (storeRequest == null)
            {
                return NotFound(new { message = $"Store request with ID {id} not found." });
            }

            if (storeRequest.Status != StoreRequestStatus.Pending)
            {
                return BadRequest(new { message = $"Store request #{id} has already been {storeRequest.Status}." });
            }

            var slug = storeRequest.DesiredSlug.Trim().ToLowerInvariant();
            var slugExists = await _context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == slug, cancellationToken);

            if (slugExists)
            {
                return BadRequest(new { message = $"Tenant slug '{slug}' is already taken by another store." });
            }

            var reviewerId = GetCurrentUserId();

            // Provision tenant
            var tenant = new Tenant
            {
                Slug = slug,
                StoreName = storeRequest.StoreName,
                OwnerCustomerId = storeRequest.RequesterUserId,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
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

            // Update store request status
            storeRequest.Status = StoreRequestStatus.Approved;
            storeRequest.AdminNotes = reviewDto?.AdminNotes ?? reviewDto?.Notes ?? "Approved by Super Administrator.";
            storeRequest.CreatedTenantId = tenant.TenantId;
            storeRequest.ReviewedAt = DateTime.UtcNow;
            storeRequest.ReviewedByUserId = reviewerId;

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToStoreRequestDto(storeRequest));
        }

        /// <summary>
        /// Rejects a store request with administrative feedback.
        /// Restricted to SuperAdministrator.
        /// </summary>
        [HttpPost("requests/{id:int}/reject")]
        [Authorize(Roles = "SuperAdministrator")]
        [ProducesResponseType(typeof(StoreRequestDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> RejectStoreRequest(int id, [FromBody] ReviewStoreRequestDto? reviewDto, CancellationToken cancellationToken)
        {
            var storeRequest = await _context.StoreRequests.FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);
            if (storeRequest == null)
            {
                return NotFound(new { message = $"Store request with ID {id} not found." });
            }

            if (storeRequest.Status != StoreRequestStatus.Pending)
            {
                return BadRequest(new { message = $"Store request #{id} has already been {storeRequest.Status}." });
            }

            var reviewerId = GetCurrentUserId();

            storeRequest.Status = StoreRequestStatus.Rejected;
            storeRequest.AdminNotes = reviewDto?.AdminNotes ?? reviewDto?.Notes ?? "Rejected by Super Administrator.";
            storeRequest.ReviewedAt = DateTime.UtcNow;
            storeRequest.ReviewedByUserId = reviewerId;

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(MapToStoreRequestDto(storeRequest));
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
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? User.FindFirst("id")?.Value
                        ?? User.FindFirst("sub")?.Value;
            return int.TryParse(claim, out var id) ? id : 0;
        }

        private string GetCurrentUserEmail()
        {
            return User.FindFirst(ClaimTypes.Email)?.Value
                   ?? User.FindFirst("email")?.Value
                   ?? "unknown@stylethread.com";
        }

        private static StoreRequestDto MapToStoreRequestDto(StoreRequest req)
        {
            return new StoreRequestDto
            {
                StoreRequestId = req.StoreRequestId,
                StoreName = req.StoreName,
                DesiredSlug = req.DesiredSlug,
                BusinessDescription = req.BusinessDescription,
                ContactEmail = req.ContactEmail,
                ContactPhone = req.ContactPhone,
                RequesterUserId = req.RequesterUserId,
                RequesterEmail = req.RequesterEmail,
                Status = req.Status,
                AdminNotes = req.AdminNotes,
                CreatedTenantId = req.CreatedTenantId,
                CreatedAt = req.CreatedAt,
                ReviewedAt = req.ReviewedAt,
                ReviewedByUserId = req.ReviewedByUserId
            };
        }
    }
}
