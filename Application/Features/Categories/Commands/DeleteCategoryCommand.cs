using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Categories.Commands
{
    public record DeleteCategoryCommand(int CategoryId) : IRequest<GenericResponse<string>>;
}
