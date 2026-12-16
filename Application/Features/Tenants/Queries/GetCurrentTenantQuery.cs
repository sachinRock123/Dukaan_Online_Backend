using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record GetCurrentTenantQuery : IRequest<GenericResponse<TenantDto>>;
}
