using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class GetAllTenantsQueryHandler(IApplicationDbcontext context) 
        : IRequestHandler<GetAllTenantsQuery, GenericResponse<List<TenantDto>>>
    {
        public async Task<GenericResponse<List<TenantDto>>> Handle(GetAllTenantsQuery request, CancellationToken cancellationToken)
        {
            var tenants = await context.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .OrderBy(t => t.TenantId)
                .ToListAsync(cancellationToken);

            var dtos = tenants.Select(TenantMapper.MapToDto).ToList();

            return new GenericResponse<List<TenantDto>>
            {
                Success = true,
                Message = "Tenants retrieved successfully.",
                Content = dtos
            };
        }
    }
}
