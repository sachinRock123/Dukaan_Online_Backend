using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record GetStoreRequestByIdQuery(int Id, int CurrentUserId, bool IsSuperAdmin) 
        : IRequest<GenericResponse<StoreRequestDto>>;
}
