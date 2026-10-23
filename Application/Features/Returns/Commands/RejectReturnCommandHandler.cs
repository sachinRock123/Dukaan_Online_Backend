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
    public class RejectReturnCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService)
        : IRequestHandler<RejectReturnCommand, GenericResponse<ReturnResponseDto>>
    {
        public async Task<GenericResponse<ReturnResponseDto>> Handle(RejectReturnCommand command, CancellationToken cancellationToken)
        {
            var id = command.ReturnRequestId;
            var request = command.Request;

            if (request == null || string.IsNullOrWhiteSpace(request.Notes))
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Please specify a reason for rejecting the return."
                };
            }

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

            returnRequest.Status = ReturnStatus.Rejected;
            returnRequest.MerchantNotes = request.Notes.Trim();

            await dbContext.SaveChangesAsync(cancellationToken);

            // Send rejection email non-blocking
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
                            "Rejected",
                            returnRequest.MerchantNotes,
                            returnRequest.RefundAmount);
                    }
                }
                catch { }
            });

            return new GenericResponse<ReturnResponseDto>
            {
                Success = true,
                Message = "Return request rejected.",
                Content = returnRequest.ToDto(returnRequest.Order)
            };
        }
    }
}
