using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record UpdateTenantSettingsCommand(
        int? TenantId,
        UpdateTenantSettingsDto Request,
        int CurrentUserId,
        bool IsSuperAdmin,
        string? RemoteIpAddress) : IRequest<GenericResponse<TenantSettingsDto>>;
}
