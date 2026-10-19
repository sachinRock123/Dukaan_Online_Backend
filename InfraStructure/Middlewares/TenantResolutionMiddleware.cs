using Application.Interfaces;
using Domain.Entities;
using InfraStructure.Context;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace InfraStructure.Middlewares
{
    public class TenantResolutionMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantResolutionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, ApplicationDbContext dbContext)
        {
            string? tenantSlug = null;
            int? tenantId = null;

            // 1. Check custom HTTP Header (useful for API clients & mobile apps)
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

            // 2. Check Query parameter ?tenant= or ?store= (ideal for development/testing on localhost)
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

            // 3. Check Subdomain / Custom Domain
            var host = context.Request.Host.Host.ToLowerInvariant();
            Tenant? resolvedTenant = null;

            if (tenantId.HasValue)
            {
                resolvedTenant = await dbContext.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .FirstOrDefaultAsync(t => t.TenantId == tenantId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(tenantSlug))
            {
                resolvedTenant = await dbContext.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .FirstOrDefaultAsync(t => t.Slug.ToLower() == tenantSlug);
            }
            else if (!host.Equals("localhost") && !host.Equals("127.0.0.1") && !host.Equals("::1"))
            {
                // Check if matching custom domain first
                resolvedTenant = await dbContext.Tenants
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
                            .IgnoreQueryFilters()
                            .Include(t => t.Settings)
                            .FirstOrDefaultAsync(t => t.Slug.ToLower() == candidateSlug);
                    }
                }
            }

            // 4. Fallback to default tenant (TenantId = 1 or slug = "default")
            resolvedTenant ??= await dbContext.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .OrderBy(t => t.TenantId)
                .FirstOrDefaultAsync();

            if (resolvedTenant != null)
            {
                tenantContext.SetTenant(resolvedTenant);
            }

            // 5. Check if SuperAdministrator role is bypassing tenant filters
            if (context.User.IsInRole("SuperAdministrator") &&
                context.Request.Headers.TryGetValue("X-Bypass-Tenant", out var bypass) &&
                string.Equals(bypass, "true", StringComparison.OrdinalIgnoreCase))
            {
                tenantContext.SetSuperAdminMode(true);
            }

            await _next(context);
        }
    }
}
