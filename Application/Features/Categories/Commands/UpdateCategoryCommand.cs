using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Categories.Commands
{
    public record UpdateCategoryCommand(CategoryDto Category) : IRequest<GenericResponse<string>>;
}
