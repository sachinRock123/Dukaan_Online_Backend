using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class GetStoreRequestsQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetStoreRequestsQuery, GenericResponse<List<StoreRequestDto>>>
    {
        public async Task<GenericResponse<List<StoreRequestDto>>> Handle(GetStoreRequestsQuery request, CancellationToken cancellationToken)
        {
            IQueryable<StoreRequest> query = context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .Include(r => r.RequesterUser)
                .AsNoTracking();

            if (!request.IsSuperAdmin)
            {
                query = query.Where(r => r.RequesterUserId == request.CurrentUserId);
            }

            if (!string.IsNullOrWhiteSpace(request.Status) && Enum.TryParse<StoreRequestStatus>(request.Status, true, out var parsedStatus))
            {
                query = query.Where(r => r.Status == parsedStatus);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim().ToLower();
                query = query.Where(r => (r.StoreName != null && r.StoreName.ToLower().Contains(term)) ||
                                         (r.DesiredSlug != null && r.DesiredSlug.ToLower().Contains(term)) ||
                                         (r.ReferenceNumber != null && r.ReferenceNumber.ToLower().Contains(term)) ||
                                         (r.BusinessName != null && r.BusinessName.ToLower().Contains(term)) ||
                                         (r.ContactEmail != null && r.ContactEmail.ToLower().Contains(term)));
            }

            var requests = await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(cancellationToken);

            var dtos = requests.Select(TenantMapper.MapToStoreRequestDto).ToList();

            return new GenericResponse<List<StoreRequestDto>>
            {
                Success = true,
                Message = "Store requests retrieved successfully.",
                Content = dtos
            };
        }
    }
}
