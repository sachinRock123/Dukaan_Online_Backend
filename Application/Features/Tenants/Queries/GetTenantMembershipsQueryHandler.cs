using Application.DTO;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class GetTenantMembershipsQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetTenantMembershipsQuery, GenericResponse<List<TenantMembershipDto>>>
    {
        public async Task<GenericResponse<List<TenantMembershipDto>>> Handle(GetTenantMembershipsQuery request, CancellationToken cancellationToken)
        {
            if (!request.IsSuperAdmin)
            {
                var isStoreAdmin = await context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == request.TenantId && m.UserId == request.CurrentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return new GenericResponse<List<TenantMembershipDto>>
                    {
                        Success = false,
                        Message = "Forbidden: You are not authorized to view memberships for this store."
                    };
                }
            }

            var memberships = await context.TenantUserMemberships
                .Where(m => m.TenantId == request.TenantId)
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
            }).ToList();

            return new GenericResponse<List<TenantMembershipDto>>
            {
                Success = true,
                Message = "Tenant memberships retrieved successfully.",
                Content = dtos
            };
        }
    }
}
