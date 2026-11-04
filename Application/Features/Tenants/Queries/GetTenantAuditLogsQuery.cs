using Application.DTO;
using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record GetTenantAuditLogsQuery(int? TenantId, int CurrentUserId, bool IsSuperAdmin) 
        : IRequest<GenericResponse<List<TenantAuditLogDto>>>;
}
