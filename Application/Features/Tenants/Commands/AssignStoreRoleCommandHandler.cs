using Application.DTO;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public class AssignStoreRoleCommandHandler(IApplicationDbcontext context)
        : IRequestHandler<AssignStoreRoleCommand, GenericResponse<TenantMembershipDto>>
    {
        public async Task<GenericResponse<TenantMembershipDto>> Handle(AssignStoreRoleCommand command, CancellationToken cancellationToken)
        {
            var tenantId = command.TenantId;
            var request = command.Request;

            if (!command.IsSuperAdmin)
            {
                var isStoreAdmin = await context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == command.CurrentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return new GenericResponse<TenantMembershipDto>
                    {
                        Success = false,
                        Message = "Forbidden: You are not authorized to assign roles for this store."
                    };
                }
            }

            var tenant = await context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);

            if (tenant == null)
            {
                return new GenericResponse<TenantMembershipDto>
                {
                    Success = false,
                    Message = $"Tenant #{tenantId} not found."
                };
            }

            Domain.Entities.Customer? targetUser = null;
            if (request.UserId.HasValue && request.UserId.Value > 0)
            {
                targetUser = await context.Customer.FirstOrDefaultAsync(c => c.Id == request.UserId.Value, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(request.Email))
            {
                targetUser = await context.Customer.FirstOrDefaultAsync(c => c.Email == request.Email.Trim(), cancellationToken);
            }

            if (targetUser == null)
            {
                return new GenericResponse<TenantMembershipDto>
                {
                    Success = false,
                    Message = "Target user not found."
                };
            }

            var membership = await context.TenantUserMemberships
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
                    AssignedByUserId = command.CurrentUserId
                };
                await context.TenantUserMemberships.AddAsync(membership, cancellationToken);
            }
            else
            {
                membership.Status = MembershipStatus.Active;
                membership.RevokedAt = null;
                membership.AssignedAt = DateTime.UtcNow;
                membership.AssignedByUserId = command.CurrentUserId;
            }

            var auditLog = new TenantAuditLog
            {
                TenantId = tenantId,
                ActorUserId = command.CurrentUserId,
                Action = "ROLE_ASSIGNED",
                Details = $"Assigned role '{request.Role}' to user '{targetUser.Email}' (ID: {targetUser.Id}) for store '{tenant.StoreName}'.",
                IpAddress = command.RemoteIpAddress,
                CreatedAt = DateTime.UtcNow
            };
            await context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<TenantMembershipDto>
            {
                Success = true,
                Message = $"Role '{request.Role}' assigned successfully.",
                Content = new TenantMembershipDto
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
                    AssignedByUserId = command.CurrentUserId
                }
            };
        }
    }
}
