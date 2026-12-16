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
    public class RevokeStoreRoleCommandHandler(IApplicationDbcontext context)
        : IRequestHandler<RevokeStoreRoleCommand, GenericResponse<string>>
    {
        public async Task<GenericResponse<string>> Handle(RevokeStoreRoleCommand command, CancellationToken cancellationToken)
        {
            var tenantId = command.TenantId;
            var request = command.Request;

            if (!command.IsSuperAdmin)
            {
                var isStoreAdmin = await context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == command.CurrentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return new GenericResponse<string>
                    {
                        Success = false,
                        Message = "Forbidden: You are not authorized to revoke roles for this store."
                    };
                }
            }

            var tenant = await context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);

            if (tenant == null)
            {
                return new GenericResponse<string>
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
                return new GenericResponse<string>
                {
                    Success = false,
                    Message = "Target user not found."
                };
            }

            var membership = await context.TenantUserMemberships
                .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == targetUser.Id && m.Role == request.Role, cancellationToken);

            if (membership == null)
            {
                return new GenericResponse<string>
                {
                    Success = false,
                    Message = $"Active membership with role '{request.Role}' not found for user."
                };
            }

            membership.Status = MembershipStatus.Revoked;
            membership.RevokedAt = DateTime.UtcNow;

            var auditLog = new TenantAuditLog
            {
                TenantId = tenantId,
                ActorUserId = command.CurrentUserId,
                Action = "ROLE_REVOKED",
                Details = $"Revoked role '{request.Role}' from user '{targetUser.Email}' (ID: {targetUser.Id}) for store '{tenant.StoreName}'.",
                IpAddress = command.RemoteIpAddress,
                CreatedAt = DateTime.UtcNow
            };
            await context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<string>
            {
                Success = true,
                Message = $"Role '{request.Role}' revoked from user '{targetUser.Email}'."
            };
        }
    }
}
