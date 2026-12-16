using Application.Features.Tenants.DTOs;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class CheckSlugAvailabilityQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<CheckSlugAvailabilityQuery, GenericResponse<SlugAvailabilityResult>>
    {
        public async Task<GenericResponse<SlugAvailabilityResult>> Handle(CheckSlugAvailabilityQuery request, CancellationToken cancellationToken)
        {
            var slug = request.Slug;
            if (string.IsNullOrWhiteSpace(slug))
            {
                return new GenericResponse<SlugAvailabilityResult>
                {
                    Success = false,
                    Message = "Slug cannot be empty.",
                    Content = new SlugAvailabilityResult { Available = false, Reason = "Slug cannot be empty." }
                };
            }

            var cleanSlug = slug.Trim().ToLowerInvariant();
            if (cleanSlug.Length < 3 || cleanSlug.Length > 50)
            {
                return new GenericResponse<SlugAvailabilityResult>
                {
                    Success = true,
                    Message = "Slug must be between 3 and 50 characters.",
                    Content = new SlugAvailabilityResult { Available = false, Slug = cleanSlug, Reason = "Slug must be between 3 and 50 characters." }
                };
            }

            var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "admin", "super-admin", "api", "store", "home", "default", "apply", "login", "register", "cart", "checkout", "settings", "status"
            };

            if (reserved.Contains(cleanSlug))
            {
                return new GenericResponse<SlugAvailabilityResult>
                {
                    Success = true,
                    Message = $"'{cleanSlug}' is a reserved platform keyword.",
                    Content = new SlugAvailabilityResult { Available = false, Slug = cleanSlug, Reason = $"'{cleanSlug}' is a reserved platform keyword." }
                };
            }

            var tenantExists = await context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == cleanSlug, cancellationToken);

            if (tenantExists)
            {
                return new GenericResponse<SlugAvailabilityResult>
                {
                    Success = true,
                    Message = $"Store slug '{cleanSlug}' is already claimed by an active store.",
                    Content = new SlugAvailabilityResult { Available = false, Slug = cleanSlug, Reason = $"Store slug '{cleanSlug}' is already claimed by an active store." }
                };
            }

            var pendingRequestExists = await context.StoreRequests
                .AnyAsync(r => r.DesiredSlug == cleanSlug && (r.Status == StoreRequestStatus.Pending || r.Status == StoreRequestStatus.UnderReview || r.Status == StoreRequestStatus.Approved || r.Status == StoreRequestStatus.InformationRequired), cancellationToken);

            if (pendingRequestExists)
            {
                return new GenericResponse<SlugAvailabilityResult>
                {
                    Success = true,
                    Message = $"Store slug '{cleanSlug}' has already been claimed by a pending storefront application.",
                    Content = new SlugAvailabilityResult { Available = false, Slug = cleanSlug, Reason = $"Store slug '{cleanSlug}' has already been claimed by a pending storefront application." }
                };
            }

            return new GenericResponse<SlugAvailabilityResult>
            {
                Success = true,
                Message = "Slug is available for registration.",
                Content = new SlugAvailabilityResult { Available = true, Slug = cleanSlug, Message = "Slug is available for registration." }
            };
        }
    }
}
