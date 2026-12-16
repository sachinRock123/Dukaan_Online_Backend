using Application.DTO;
using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record GetStoreRequestsQuery(
        string? Status,
        string? Search,
        int CurrentUserId,
        bool IsSuperAdmin) : IRequest<GenericResponse<List<StoreRequestDto>>>;
}
