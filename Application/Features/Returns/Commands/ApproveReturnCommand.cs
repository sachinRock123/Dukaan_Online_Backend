using Application.Features.Returns.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Commands
{
    public record ApproveReturnCommand(int ReturnRequestId, ReviewReturnRequestDto Request) 
        : IRequest<GenericResponse<ReturnResponseDto>>;
}
