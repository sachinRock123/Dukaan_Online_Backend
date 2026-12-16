using Application.DTO;
using MediatR;
using System;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record GetTenantAuditLogsQuery(
        int? TenantId = null,
        int CurrentUserId = 0,
        bool IsSuperAdmin = false,
        string? SearchTerm = null,
        string? Action = null,
        DateTime? StartDate = null,
        DateTime? EndDate = null,
        int Page = 1,
        int PageSize = 50) : IRequest<GenericResponse<PagedAuditLogsResultDto>>;

    public record GetAuditLogActionsQuery : IRequest<GenericResponse<List<string>>>;
}
