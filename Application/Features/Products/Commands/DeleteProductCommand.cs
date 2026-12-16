using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Products.Commands
{
    public record DeleteProductCommand(int ProductId) : IRequest<GenericResponse<string>>;
}
