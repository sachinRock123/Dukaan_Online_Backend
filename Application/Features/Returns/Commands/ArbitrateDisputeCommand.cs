using Application.Features.Returns.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Commands
{
    public record ArbitrateDisputeCommand(int ReturnRequestId, ArbitrateDisputeDto Request) 
        : IRequest<GenericResponse<ReturnResponseDto>>;
}
