using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record AssignStoreAdminCommand(
        int Id,
        AssignStoreAdminDto Request,
        int ReviewerId,
        string? RemoteIpAddress) : IRequest<GenericResponse<StoreRequestDto>>;
}
