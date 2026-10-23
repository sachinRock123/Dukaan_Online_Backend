using Application.Features.Returns.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Commands
{
    public record EscalateDisputeCommand(int ReturnRequestId, int CustomerId, EscalateDisputeDto Request) 
        : IRequest<GenericResponse<ReturnResponseDto>>;
}
