using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Brands.Commands
{
    public record DeleteBrandCommand(int BrandId) : IRequest<GenericResponse<string>>;
}
