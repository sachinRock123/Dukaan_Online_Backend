using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class GetCurrentTenantQueryHandler(
        IApplicationDbcontext context,
        ITenantContext tenantContext) : IRequestHandler<GetCurrentTenantQuery, GenericResponse<TenantDto>>
    {
        public async Task<GenericResponse<TenantDto>> Handle(GetCurrentTenantQuery request, CancellationToken cancellationToken)
        {
            var tenant = tenantContext.CurrentTenant;

            if (tenant == null)
            {
                // Fallback: look up default tenant
                tenant = await context.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .OrderBy(t => t.TenantId)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            if (tenant == null)
            {
                return new GenericResponse<TenantDto>
                {
                    Success = false,
                    Message = "No active tenant found."
                };
            }

            if (tenant.Settings == null)
            {
                tenant.Settings = await context.TenantSettings
                    .FirstOrDefaultAsync(s => s.TenantId == tenant.TenantId, cancellationToken);
            }

            return new GenericResponse<TenantDto>
            {
                Success = true,
                Message = "Current tenant retrieved successfully.",
                Content = TenantMapper.MapToDto(tenant)
            };
        }
    }
}
