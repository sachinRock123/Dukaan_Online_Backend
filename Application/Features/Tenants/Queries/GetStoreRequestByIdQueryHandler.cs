using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class GetStoreRequestByIdQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetStoreRequestByIdQuery, GenericResponse<StoreRequestDto>>
    {
        public async Task<GenericResponse<StoreRequestDto>> Handle(GetStoreRequestByIdQuery request, CancellationToken cancellationToken)
        {
            var req = await context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .Include(r => r.RequesterUser)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.StoreRequestId == request.Id, cancellationToken);

            if (req == null)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Store request #{request.Id} not found."
                };
            }

            if (!request.IsSuperAdmin && req.RequesterUserId != request.CurrentUserId)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = "Forbidden: You are not authorized to view this request."
                };
            }

            return new GenericResponse<StoreRequestDto>
            {
                Success = true,
                Message = "Store request retrieved successfully.",
                Content = TenantMapper.MapToStoreRequestDto(req)
            };
        }
    }
}
