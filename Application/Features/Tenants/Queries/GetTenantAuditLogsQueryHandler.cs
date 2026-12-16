using Application.DTO;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class GetTenantAuditLogsQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetTenantAuditLogsQuery, GenericResponse<PagedAuditLogsResultDto>>,
          IRequestHandler<GetAuditLogActionsQuery, GenericResponse<List<string>>>
    {
        public async Task<GenericResponse<PagedAuditLogsResultDto>> Handle(GetTenantAuditLogsQuery request, CancellationToken cancellationToken)
        {
            if (request.TenantId.HasValue && !request.IsSuperAdmin)
            {
                var isStoreAdmin = await context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == request.TenantId.Value && m.UserId == request.CurrentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return new GenericResponse<PagedAuditLogsResultDto>
                    {
                        Success = false,
                        Message = "Forbidden: You are not authorized to view audit logs for this store."
                    };
                }
            }

            IQueryable<TenantAuditLog> query = context.TenantAuditLogs
                .Include(l => l.Tenant)
                .Include(l => l.ActorUser);

            // Filter by Tenant
            if (request.TenantId.HasValue)
            {
                query = query.Where(l => l.TenantId == request.TenantId.Value);
            }

            // Filter by Action Type
            if (!string.IsNullOrWhiteSpace(request.Action) && !request.Action.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            {
                var actionFilter = request.Action.Trim().ToUpperInvariant();
                query = query.Where(l => l.Action.ToUpper() == actionFilter);
            }

            // Filter by Date Range
            if (request.StartDate.HasValue)
            {
                var start = request.StartDate.Value.Date;
                query = query.Where(l => l.CreatedAt >= start);
            }

            if (request.EndDate.HasValue)
            {
                var end = request.EndDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(l => l.CreatedAt <= end);
            }

            // Search Keyword Filter
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLowerInvariant();
                query = query.Where(l =>
                    l.Action.ToLower().Contains(term) ||
                    (l.Details != null && l.Details.ToLower().Contains(term)) ||
                    (l.IpAddress != null && l.IpAddress.ToLower().Contains(term)) ||
                    (l.ActorUser != null && l.ActorUser.Email != null && l.ActorUser.Email.ToLower().Contains(term)) ||
                    (l.Tenant != null && l.Tenant.Slug.ToLower().Contains(term)) ||
                    (l.Tenant != null && l.Tenant.StoreName.ToLower().Contains(term)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 500);

            var logs = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var dtos = logs.Select(l => new TenantAuditLogDto
            {
                AuditLogId = l.AuditLogId,
                TenantId = l.TenantId,
                TenantSlug = l.Tenant?.Slug ?? string.Empty,
                StoreName = l.Tenant?.StoreName ?? string.Empty,
                ActorUserId = l.ActorUserId,
                ActorEmail = l.ActorUser?.Email ?? string.Empty,
                Action = l.Action,
                Details = l.Details,
                IpAddress = l.IpAddress,
                PreviousStateJson = l.PreviousStateJson,
                NewStateJson = l.NewStateJson,
                CreatedAt = l.CreatedAt
            }).ToList();

            return new GenericResponse<PagedAuditLogsResultDto>
            {
                Success = true,
                Message = "Audit logs retrieved successfully.",
                Content = new PagedAuditLogsResultDto
                {
                    Items = dtos,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize
                }
            };
        }

        public async Task<GenericResponse<List<string>>> Handle(GetAuditLogActionsQuery request, CancellationToken cancellationToken)
        {
            var dbActions = await context.TenantAuditLogs
                .Select(l => l.Action)
                .Distinct()
                .ToListAsync(cancellationToken);

            var standardActions = new List<string>
            {
                "WEBSITE_HOLD",
                "WEBSITE_REACTIVATED",
                "STORE_APPROVED",
                "STORE_PROVISIONED",
                "STORE_REJECTED",
                "STORE_SETTINGS_UPDATED",
                "INVOICE_GENERATED",
                "INVOICE_PAID",
                "INVOICE_OVERDUE_ALERT",
                "CUSTOM_DOMAIN_VERIFIED",
                "CUSTOM_DOMAIN_VERIFICATION_FAILED",
                "ROLE_ASSIGNED",
                "ROLE_REVOKED"
            };

            var allActions = standardActions
                .Concat(dbActions)
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(a => a)
                .ToList();

            return new GenericResponse<List<string>>
            {
                Success = true,
                Message = "Distinct audit action types retrieved successfully.",
                Content = allActions
            };
        }
    }
}
