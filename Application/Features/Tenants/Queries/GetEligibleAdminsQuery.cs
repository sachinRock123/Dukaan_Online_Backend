using Application.DTO;
using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public record GetEligibleAdminsQuery : IRequest<GenericResponse<List<EligibleAdminDto>>>;
}
