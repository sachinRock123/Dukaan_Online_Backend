using Application.Features.Returns.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Commands
{
    public record CreateReturnRequestCommand(int CustomerId, CreateReturnRequestDto Request) 
        : IRequest<GenericResponse<ReturnResponseDto>>;
}
