using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Products.Commands
{
    public record UpdateProductCommand(ProductDto Product) : IRequest<GenericResponse<string>>;
}
