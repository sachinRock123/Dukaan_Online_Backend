using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public class RejectStoreRequestCommandHandler(IApplicationDbcontext context)
        : IRequestHandler<RejectStoreRequestCommand, GenericResponse<StoreRequestDto>>
    {
        public async Task<GenericResponse<StoreRequestDto>> Handle(RejectStoreRequestCommand command, CancellationToken cancellationToken)
        {
            var id = command.Id;
            var reviewDto = command.ReviewDto;

            var storeRequest = await context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);

            if (storeRequest == null)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Store request with ID {id} not found."
                };
            }

            storeRequest.Status = StoreRequestStatus.Rejected;
            storeRequest.RejectionReason = reviewDto?.RejectionReason ?? reviewDto?.AdminNotes ?? reviewDto?.Notes ?? "Rejected by Super Administrator.";
            storeRequest.AdminNotes = reviewDto?.AdminNotes ?? reviewDto?.Notes;
            storeRequest.ReviewedAt = DateTime.UtcNow;
            storeRequest.ReviewedByUserId = command.ReviewerId;

            await context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<StoreRequestDto>
            {
                Success = true,
                Message = "Store request rejected successfully.",
                Content = TenantMapper.MapToStoreRequestDto(storeRequest)
            };
        }
    }
}
