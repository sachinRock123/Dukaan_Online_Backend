using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record CreateTenantCommand(CreateTenantDto Request) : IRequest<GenericResponse<TenantDto>>;
}
