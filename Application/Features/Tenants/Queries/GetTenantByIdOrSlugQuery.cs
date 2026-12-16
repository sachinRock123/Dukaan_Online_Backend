using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record GetTenantByIdOrSlugQuery(string IdOrSlug) : IRequest<GenericResponse<TenantDto>>;
}
