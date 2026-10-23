using Application.Features.Returns.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Commands
{
    public record ReceiveAndRefundCommand(int ReturnRequestId, ReceiveAndRefundRequestDto Request) 
        : IRequest<GenericResponse<ReturnResponseDto>>;
}
