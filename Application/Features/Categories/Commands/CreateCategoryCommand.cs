using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Categories.Commands
{
    public record CreateCategoryCommand(CategoryDto Category) : IRequest<GenericResponse<CategoryDto>>;
}
