using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record AssignStoreRoleCommand(
        int TenantId,
        StoreAssignRoleDto Request,
        int CurrentUserId,
        bool IsSuperAdmin,
        string? RemoteIpAddress) : IRequest<GenericResponse<TenantMembershipDto>>;
}
