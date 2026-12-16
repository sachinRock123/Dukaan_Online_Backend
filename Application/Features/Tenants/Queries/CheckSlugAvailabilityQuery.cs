using Application.Features.Tenants.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record CheckSlugAvailabilityQuery(string Slug) : IRequest<GenericResponse<SlugAvailabilityResult>>;
}
