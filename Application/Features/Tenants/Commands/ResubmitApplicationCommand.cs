using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record ResubmitApplicationCommand(
        string ReferenceNumber,
        ResubmitStoreRequestDto Request) : IRequest<GenericResponse<StoreApplicationStatusDto>>;
}
