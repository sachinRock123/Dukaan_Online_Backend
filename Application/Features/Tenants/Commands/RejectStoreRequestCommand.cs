using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record RejectStoreRequestCommand(
        int Id,
        ReviewStoreRequestDto? ReviewDto,
        int ReviewerId) : IRequest<GenericResponse<StoreRequestDto>>;
}
