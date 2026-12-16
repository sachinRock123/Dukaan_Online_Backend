using Application.Features.Returns.DTOs;
using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Queries
{
    public record GetSellerReturnsQuery(string? Status, string? Search) 
        : IRequest<GenericResponse<List<ReturnResponseDto>>>;
}
