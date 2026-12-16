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
    public class RequestInformationCommandHandler(IApplicationDbcontext context)
        : IRequestHandler<RequestInformationCommand, GenericResponse<StoreRequestDto>>
    {
        public async Task<GenericResponse<StoreRequestDto>> Handle(RequestInformationCommand command, CancellationToken cancellationToken)
        {
            var storeRequest = await context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .FirstOrDefaultAsync(r => r.StoreRequestId == command.Id, cancellationToken);

            if (storeRequest == null)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Store request #{command.Id} not found."
                };
            }

            if (string.IsNullOrWhiteSpace(command.ReviewDto.InquiryNotes))
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = "Inquiry notes detailing the information required must be provided."
                };
            }

            storeRequest.Status = StoreRequestStatus.InformationRequired;
            storeRequest.InquiryNotes = command.ReviewDto.InquiryNotes.Trim();
            if (!string.IsNullOrWhiteSpace(command.ReviewDto.AdminNotes))
            {
                storeRequest.AdminNotes = command.ReviewDto.AdminNotes.Trim();
            }
            storeRequest.ReviewedAt = DateTime.UtcNow;
            storeRequest.ReviewedByUserId = command.ReviewerId;

            await context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<StoreRequestDto>
            {
                Success = true,
                Message = "Information requested successfully.",
                Content = TenantMapper.MapToStoreRequestDto(storeRequest)
            };
        }
    }
}
