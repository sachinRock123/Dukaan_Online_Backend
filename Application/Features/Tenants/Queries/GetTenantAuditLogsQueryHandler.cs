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
    public class GetTenantAuditLogsQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetTenantAuditLogsQuery, GenericResponse<List<TenantAuditLogDto>>>
    {
        public async Task<GenericResponse<List<TenantAuditLogDto>>> Handle(GetTenantAuditLogsQuery request, CancellationToken cancellationToken)
        {
            if (request.TenantId.HasValue && !request.IsSuperAdmin)
            {
                var isStoreAdmin = await context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == request.TenantId.Value && m.UserId == request.CurrentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return new GenericResponse<List<TenantAuditLogDto>>
                    {
                        Success = false,
                        Message = "Forbidden: You are not authorized to view audit logs for this store."
                    };
                }
            }

            IQueryable<TenantAuditLog> query = context.TenantAuditLogs
                .Include(l => l.Tenant)
                .Include(l => l.ActorUser);

            if (request.TenantId.HasValue)
            {
                query = query.Where(l => l.TenantId == request.TenantId.Value);
            }

            var logs = await query
                .OrderByDescending(l => l.CreatedAt)
                .Take(100)
                .ToListAsync(cancellationToken);

            var dtos = logs.Select(l => new TenantAuditLogDto
            {
                AuditLogId = l.AuditLogId,
                TenantId = l.TenantId,
                TenantSlug = l.Tenant?.Slug ?? string.Empty,
                ActorUserId = l.ActorUserId,
                ActorEmail = l.ActorUser?.Email ?? string.Empty,
                Action = l.Action,
                Details = l.Details,
                IpAddress = l.IpAddress,
                CreatedAt = l.CreatedAt
            }).ToList();

            return new GenericResponse<List<TenantAuditLogDto>>
            {
                Success = true,
                Message = "Audit logs retrieved successfully.",
                Content = dtos
            };
        }
    }
}
