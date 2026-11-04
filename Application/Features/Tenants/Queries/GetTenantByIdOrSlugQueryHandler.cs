using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class GetTenantByIdOrSlugQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetTenantByIdOrSlugQuery, GenericResponse<TenantDto>>
    {
        public async Task<GenericResponse<TenantDto>> Handle(GetTenantByIdOrSlugQuery request, CancellationToken cancellationToken)
        {
            var idOrSlug = request.IdOrSlug?.Trim();
            if (string.IsNullOrWhiteSpace(idOrSlug))
            {
                return new GenericResponse<TenantDto>
                {
                    Success = false,
                    Message = "Tenant ID or Slug is required."
                };
            }

            Tenant? tenant;
            if (int.TryParse(idOrSlug, out var id))
            {
                tenant = await context.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .FirstOrDefaultAsync(t => t.TenantId == id, cancellationToken);
            }
            else
            {
                var lowerSlug = idOrSlug.ToLowerInvariant();
                tenant = await context.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .FirstOrDefaultAsync(t => t.Slug == lowerSlug, cancellationToken);
            }

            if (tenant == null)
            {
                return new GenericResponse<TenantDto>
                {
                    Success = false,
                    Message = $"Tenant '{idOrSlug}' not found."
                };
            }

            return new GenericResponse<TenantDto>
            {
                Success = true,
                Message = "Tenant retrieved successfully.",
                Content = TenantMapper.MapToDto(tenant)
            };
        }
    }
}
