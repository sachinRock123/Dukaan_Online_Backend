using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record RequestInformationCommand(
        int Id,
        ReviewStoreRequestDto ReviewDto,
        int ReviewerId) : IRequest<GenericResponse<StoreRequestDto>>;
}
