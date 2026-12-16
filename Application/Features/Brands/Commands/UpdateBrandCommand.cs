using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Brands.Commands
{
    public record UpdateBrandCommand(BrandDto Brand) : IRequest<GenericResponse<string>>;
}
