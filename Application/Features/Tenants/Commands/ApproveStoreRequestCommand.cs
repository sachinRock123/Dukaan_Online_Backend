using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record ApproveStoreRequestCommand(
        int Id,
        ReviewStoreRequestDto? ReviewDto,
        int ReviewerId,
        string? RemoteIpAddress) : IRequest<GenericResponse<StoreRequestDto>>;
}
