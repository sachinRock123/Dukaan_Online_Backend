using Application.Features.Returns.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Queries
{
    public record GetReturnForOrderQuery(int OrderId, int CustomerId, bool IsStaff) 
        : IRequest<GenericResponse<ReturnResponseDto?>>;
}
