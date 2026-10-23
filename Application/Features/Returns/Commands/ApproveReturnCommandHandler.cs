using Application.Features.Returns.DTOs;
using Application.Features.Returns.Mappers;
using Application.Interfaces;
using Application.Interfaces.IEmailService;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Commands
{
    public class ApproveReturnCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService)
        : IRequestHandler<ApproveReturnCommand, GenericResponse<ReturnResponseDto>>
    {
        public async Task<GenericResponse<ReturnResponseDto>> Handle(ApproveReturnCommand command, CancellationToken cancellationToken)
        {
            var id = command.ReturnRequestId;
            var request = command.Request;

            var returnRequest = await dbContext.ReturnRequests
                .Include(r => r.Order)
                    .ThenInclude(o => o.Customer)
                .FirstOrDefaultAsync(r => r.ReturnRequestId == id, cancellationToken);

            if (returnRequest == null)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Return request not found."
                };
            }

            if (returnRequest.Status != ReturnStatus.Requested && returnRequest.Status != ReturnStatus.Disputed)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = $"Cannot approve return in status '{returnRequest.Status}'."
                };
            }

            returnRequest.Status = ReturnStatus.Approved;
            returnRequest.ApprovedAt = DateTime.UtcNow;
            returnRequest.MerchantNotes = request?.Notes?.Trim();

            await dbContext.SaveChangesAsync(cancellationToken);

            // Send status email non-blocking
            _ = Task.Run(async () =>
            {
                try
                {
                    if (returnRequest.Order?.Customer != null && !string.IsNullOrWhiteSpace(returnRequest.Order.Customer.Email))
                    {
                        var custName = $"{returnRequest.Order.Customer.FirstName} {returnRequest.Order.Customer.LastName}".Trim();
                        await emailService.SendReturnStatusUpdatedEmail(
                            returnRequest.Order.Customer.Email,
                            custName,
                            returnRequest.OrderId,
                            returnRequest.ReturnRequestId,
                            "Approved",
                            returnRequest.MerchantNotes,
                            returnRequest.RefundAmount);
                    }
                }
                catch { }
            });

            return new GenericResponse<ReturnResponseDto>
            {
                Success = true,
                Message = "Return request approved. Customer notified.",
                Content = returnRequest.ToDto(returnRequest.Order)
            };
        }
    }
}
