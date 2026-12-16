using Application.Interfaces;
using Domain.Entities;
using InfraStructure.Context;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace WebApi.Middleware
{
    public class TenantResolutionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IMemoryCache _cache;
        private static readonly TimeSpan CacheSlidingExpiration = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan CacheAbsoluteExpiration = TimeSpan.FromHours(1);

        public TenantResolutionMiddleware(RequestDelegate next, IMemoryCache cache)
        {
            _next = next;
            _cache = cache;
        }

        public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, ApplicationDbContext dbContext)
        {
            string? tenantSlug = null;
            int? tenantId = null;

            var path = context.Request.Path.Value ?? string.Empty;

            // Identify platform-level or administrative requests that operate above individual tenants
            bool isPlatformOrSuperAdminRequest =
                path.StartsWith("/api/admin/auth/super-admin", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/admin/auth/store-admin-login", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/PlatformSeed", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/platform", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/demo-bookings", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/Webhooks", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/Tenant/requests", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/Tenant/request-store", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/Tenant/apply", StringComparison.OrdinalIgnoreCase) ||
                path.Equals("/api/Tenant", StringComparison.OrdinalIgnoreCase) ||
                (context.User.Identity?.IsAuthenticated == true && (context.User.IsInRole("SuperAdministrator") || context.User.HasClaim("is_super_admin", "true")));

            if (isPlatformOrSuperAdminRequest)
            {
                tenantContext.SetSuperAdminMode(true);
            }

            // 0. Check Route path: /api/store/{storeSlug}/... or /store/{storeSlug}/... or /api/Tenant/{tenantId}/...
            if (path.StartsWith("/api/store/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/store/", StringComparison.OrdinalIgnoreCase))
            {
                var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < segments.Length - 1; i++)
                {
                    if (string.Equals(segments[i], "store", StringComparison.OrdinalIgnoreCase))
                    {
                        var candidate = segments[i + 1].Trim().ToLowerInvariant();
                        if (!string.IsNullOrWhiteSpace(candidate) && !candidate.Equals("requests", StringComparison.OrdinalIgnoreCase))
                        {
                            tenantSlug = candidate;
                            break;
                        }
                    }
                }
            }
            else if (path.StartsWith("/api/Tenant/", StringComparison.OrdinalIgnoreCase))
            {
                var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (segments.Length >= 2)
                {
                    var candidate = segments[1].Equals("Tenant", StringComparison.OrdinalIgnoreCase) && segments.Length > 2 
                        ? segments[2] 
                        : segments[1];

                    if (int.TryParse(candidate, out var parsedRouteId))
                    {
                        tenantId = parsedRouteId;
                    }
                    else if (!candidate.Equals("current", StringComparison.OrdinalIgnoreCase) &&
                             !candidate.Equals("requests", StringComparison.OrdinalIgnoreCase) &&
                             !candidate.Equals("request-store", StringComparison.OrdinalIgnoreCase) &&
                             !candidate.Equals("apply", StringComparison.OrdinalIgnoreCase) &&
                             !candidate.Equals("eligible-admins", StringComparison.OrdinalIgnoreCase) &&
                             !candidate.Equals("audit-logs", StringComparison.OrdinalIgnoreCase) &&
                             !candidate.Equals("settings", StringComparison.OrdinalIgnoreCase))
                    {
                        tenantSlug = candidate.Trim().ToLowerInvariant();
                    }
                }
            }

            // 1. Check custom HTTP Header
            if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var headerTenantId) &&
                int.TryParse(headerTenantId, out var parsedId))
            {
                tenantId = parsedId;
            }
            else if (context.Request.Headers.TryGetValue("X-Tenant-Slug", out var headerTenantSlug) &&
                     !string.IsNullOrWhiteSpace(headerTenantSlug))
            {
                tenantSlug = headerTenantSlug.ToString().Trim().ToLowerInvariant();
            }

            // 2. Check Query parameter ?tenant= or ?store=
            if (tenantId == null && string.IsNullOrWhiteSpace(tenantSlug))
            {
                if (context.Request.Query.TryGetValue("tenant", out var queryTenant) && !string.IsNullOrWhiteSpace(queryTenant))
                {
                    tenantSlug = queryTenant.ToString().Trim().ToLowerInvariant();
                }
                else if (context.Request.Query.TryGetValue("store", out var queryStore) && !string.IsNullOrWhiteSpace(queryStore))
                {
                    tenantSlug = queryStore.ToString().Trim().ToLowerInvariant();
                }
            }

            // 2.5 Check Authenticated User Claims (tenant_slug / tenant_id)
            if (tenantId == null && string.IsNullOrWhiteSpace(tenantSlug) && context.User.Identity?.IsAuthenticated == true)
            {
                var tokenSlug = context.User.FindFirst("tenant_slug")?.Value;
                if (!string.IsNullOrWhiteSpace(tokenSlug))
                {
                    tenantSlug = tokenSlug.Trim().ToLowerInvariant();
                }
                else
                {
                    var tokenTenantIdStr = context.User.FindFirst("tenant_id")?.Value;
                    if (int.TryParse(tokenTenantIdStr, out var parsedTokenTenantId) && parsedTokenTenantId > 0)
                    {
                        tenantId = parsedTokenTenantId;
                    }
                }
            }

            // 3. Resolve Tenant with Caching
            var host = context.Request.Host.Host.ToLowerInvariant();
            Tenant? resolvedTenant = null;

            if (tenantId.HasValue)
            {
                var cacheKey = $"tenant:id:{tenantId.Value}";
                if (!_cache.TryGetValue(cacheKey, out resolvedTenant))
                {
                    resolvedTenant = await dbContext.Tenants
                        .AsNoTracking()
                        .IgnoreQueryFilters()
                        .Include(t => t.Settings)
                        .FirstOrDefaultAsync(t => t.TenantId == tenantId.Value);

                    if (resolvedTenant != null)
                    {
                        CacheTenant(resolvedTenant);
                    }
                }
            }
            else if (!string.IsNullOrWhiteSpace(tenantSlug))
            {
                var cacheKey = $"tenant:slug:{tenantSlug}";
                if (!_cache.TryGetValue(cacheKey, out resolvedTenant))
                {
                    resolvedTenant = await dbContext.Tenants
                        .AsNoTracking()
                        .IgnoreQueryFilters()
                        .Include(t => t.Settings)
                        .FirstOrDefaultAsync(t => t.Slug.ToLower() == tenantSlug);

                    // If "dukaanonline" or "platform" was passed as tenant slug, map to the default platform tenant
                    if (resolvedTenant == null && (tenantSlug == "dukaanonline" || tenantSlug == "platform"))
                    {
                        resolvedTenant = await dbContext.Tenants
                            .AsNoTracking()
                            .IgnoreQueryFilters()
                            .Include(t => t.Settings)
                            .FirstOrDefaultAsync(t => t.Slug.ToLower() == "default" || t.TenantId == 1);
                    }

                    if (resolvedTenant != null)
                    {
                        CacheTenant(resolvedTenant);
                    }
                }
            }
            else if (!host.Equals("localhost") && !host.Equals("127.0.0.1") && !host.Equals("::1"))
            {
                var cacheKey = $"tenant:host:{host}";
                if (!_cache.TryGetValue(cacheKey, out resolvedTenant))
                {
                    // Check if matching custom domain first
                    resolvedTenant = await dbContext.Tenants
                        .AsNoTracking()
                        .IgnoreQueryFilters()
                        .Include(t => t.Settings)
                        .FirstOrDefaultAsync(t => t.CustomDomain != null && t.CustomDomain.ToLower() == host);

                    // Check subdomain
                    if (resolvedTenant == null)
                    {
                        var hostParts = host.Split('.');
                        if (hostParts.Length > 2)
                        {
                            var candidateSlug = hostParts[0];
                            resolvedTenant = await dbContext.Tenants
                                .AsNoTracking()
                                .IgnoreQueryFilters()
                                .Include(t => t.Settings)
                                .FirstOrDefaultAsync(t => t.Slug.ToLower() == candidateSlug);
                        }
                    }

                    if (resolvedTenant != null)
                    {
                        CacheTenant(resolvedTenant);
                        _cache.Set(cacheKey, resolvedTenant, GetCacheOptions());
                    }
                }
            }

            // 4. Safe Fallback handling: If an explicit store was requested by external host or route and not found, return 404
            bool isExplicitStoreTargeted = tenantId.HasValue ||
                                           (!string.IsNullOrWhiteSpace(tenantSlug) && tenantSlug != "dukaanonline" && tenantSlug != "platform" && tenantSlug != "default") ||
                                           (!host.Equals("localhost") && !host.Equals("127.0.0.1") && !host.Equals("::1"));

            if (resolvedTenant == null && isExplicitStoreTargeted && !isPlatformOrSuperAdminRequest)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    code = "STORE_NOT_FOUND",
                    message = "The requested online store could not be found."
                });
                return;
            }

            // Fallback to default tenant only when on root/localhost development without explicit tenant
            if (resolvedTenant == null)
            {
                const string defaultCacheKey = "tenant:default";
                if (!_cache.TryGetValue(defaultCacheKey, out resolvedTenant))
                {
                    resolvedTenant = await dbContext.Tenants
                        .AsNoTracking()
                        .IgnoreQueryFilters()
                        .Include(t => t.Settings)
                        .OrderBy(t => t.TenantId)
                        .FirstOrDefaultAsync();

                    if (resolvedTenant != null)
                    {
                        _cache.Set(defaultCacheKey, resolvedTenant, GetCacheOptions());
                        CacheTenant(resolvedTenant);
                    }
                }
            }

            if (resolvedTenant != null)
            {
                tenantContext.SetTenant(resolvedTenant);
            }

            // 5. Store Hold / Suspension Enforcement
            if (resolvedTenant != null && (resolvedTenant.Status == TenantStatus.OnHold || resolvedTenant.Status == TenantStatus.Suspended))
            {
                var isSuperAdmin = (context.User.Identity?.IsAuthenticated == true && (context.User.IsInRole("SuperAdministrator") || context.User.HasClaim("is_super_admin", "true"))) || isPlatformOrSuperAdminRequest;
                if (!isSuperAdmin)
                {
                    bool isOwnerBillingOrAuthOperation = 
                        path.StartsWith("/api/Customer/login", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/api/Customer/register", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/api/Customer/refresh-token", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/api/Customer/logout", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/api/auth", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/api/billing", StringComparison.OrdinalIgnoreCase) ||
                        path.Contains("/invoices", StringComparison.OrdinalIgnoreCase) ||
                        (path.StartsWith("/api/Tenant", StringComparison.OrdinalIgnoreCase) && context.Request.Method == "GET");

                    if (!isOwnerBillingOrAuthOperation)
                    {
                        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            status = resolvedTenant.Status.ToString(),
                            code = "STORE_ON_HOLD",
                            message = "This store is temporarily on hold. Please contact store management or try again later.",
                            reason = resolvedTenant.SuspensionReason
                        });
                        return;
                    }
                }
            }

            // 6. Cross-Tenant IDOR and Token Validation Guard
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var isSuperAdmin = context.User.IsInRole("SuperAdministrator") || context.User.HasClaim("is_super_admin", "true");
                if (isSuperAdmin)
                {
                    tenantContext.SetSuperAdminMode(true);
                }
                else if (resolvedTenant != null)
                {
                    var tokenSlug = context.User.FindFirst("tenant_slug")?.Value;
                    var tokenTenantIdStr = context.User.FindFirst("tenant_id")?.Value;

                    // Allow public reading of tenant info/branding without cross-tenant rejection
                    var isPublicTenantRead = path.StartsWith("/api/Tenant", StringComparison.OrdinalIgnoreCase) &&
                                             context.Request.Method == "GET" &&
                                             !path.Contains("/audit-logs", StringComparison.OrdinalIgnoreCase) &&
                                             !path.Contains("/memberships", StringComparison.OrdinalIgnoreCase);

                    if (!isPublicTenantRead)
                    {
                        if (!string.IsNullOrWhiteSpace(tokenSlug))
                        {
                            if (!string.Equals(tokenSlug, resolvedTenant.Slug, StringComparison.OrdinalIgnoreCase))
                            {
                                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                                context.Response.ContentType = "application/json";
                                await context.Response.WriteAsJsonAsync(new
                                {
                                    success = false,
                                    message = $"Cross-tenant access forbidden: Your active session is scoped to store '{tokenSlug}', but you attempted to access store '{resolvedTenant.Slug}'."
                                });
                                return;
                            }
                        }
                        else if (int.TryParse(tokenTenantIdStr, out var tokenTenantId) && tokenTenantId > 0)
                        {
                            if (tokenTenantId != resolvedTenant.TenantId)
                            {
                                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                                context.Response.ContentType = "application/json";
                                await context.Response.WriteAsJsonAsync(new
                                {
                                    success = false,
                                    message = $"Cross-tenant access forbidden: Your active session belongs to tenant #{tokenTenantId}, not store '{resolvedTenant.Slug}'."
                                });
                                return;
                            }
                        }
                    }
                }
            }

            await _next(context);
        }

        private void CacheTenant(Tenant tenant)
        {
            var options = GetCacheOptions();
            _cache.Set($"tenant:id:{tenant.TenantId}", tenant, options);
            if (!string.IsNullOrWhiteSpace(tenant.Slug))
            {
                _cache.Set($"tenant:slug:{tenant.Slug.ToLowerInvariant()}", tenant, options);
            }
        }

        private static MemoryCacheEntryOptions GetCacheOptions()
        {
            return new MemoryCacheEntryOptions
            {
                SlidingExpiration = CacheSlidingExpiration,
                AbsoluteExpirationRelativeToNow = CacheAbsoluteExpiration
            };
        }
    }
}
