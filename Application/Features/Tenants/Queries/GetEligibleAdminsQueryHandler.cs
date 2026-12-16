using Application.DTO;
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
    public class GetEligibleAdminsQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetEligibleAdminsQuery, GenericResponse<List<EligibleAdminDto>>>
    {
        public async Task<GenericResponse<List<EligibleAdminDto>>> Handle(GetEligibleAdminsQuery request, CancellationToken cancellationToken)
        {
            var users = await context.Customer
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
            }).ToList();

            return new GenericResponse<List<EligibleAdminDto>>
            {
                Success = true,
                Message = "Eligible admins retrieved successfully.",
                Content = dtos
            };
        }
    }
}
