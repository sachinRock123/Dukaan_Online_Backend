using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Brands.Commands
{
    public record CreateBrandCommand(BrandDto Brand) : IRequest<GenericResponse<BrandDto>>;
}
