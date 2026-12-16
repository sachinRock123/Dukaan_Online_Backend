using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Products.Commands
{
    public record CreateProductCommand(ProductDto Product) : IRequest<GenericResponse<ProductDto>>;
}
