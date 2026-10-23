using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.CartFeature.Commands
{
    public record DeleteCartItemCommand(int CartId) : IRequest<GenericResponse<string>>;
}
