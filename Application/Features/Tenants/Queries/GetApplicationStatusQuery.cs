using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record GetApplicationStatusQuery(string ReferenceNumber, string Email) 
        : IRequest<GenericResponse<StoreApplicationStatusDto>>;
}
