using Application.Features.Returns.DTOs;
using Application.Features.Returns.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Commands
{
    public class EscalateDisputeCommandHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<EscalateDisputeCommand, GenericResponse<ReturnResponseDto>>
    {
        public async Task<GenericResponse<ReturnResponseDto>> Handle(EscalateDisputeCommand command, CancellationToken cancellationToken)
        {
            var id = command.ReturnRequestId;
            var customerId = command.CustomerId;
            var request = command.Request;

            var returnRequest = await dbContext.ReturnRequests
                .Include(r => r.Order)
                .FirstOrDefaultAsync(r => r.ReturnRequestId == id, cancellationToken);

            if (returnRequest == null)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Return request not found."
                };
            }

            if (returnRequest.CustomerId != customerId)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Forbidden: Cannot escalate a dispute for another customer's return."
                };
            }

            if (returnRequest.Status != ReturnStatus.Rejected)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Only rejected returns can be escalated to platform dispute."
                };
            }

            returnRequest.Status = ReturnStatus.Disputed;
            returnRequest.CustomerNotes = $"{returnRequest.CustomerNotes} | [DISPUTE ESCALATION: {request?.DisputeReason}]".Trim();

            await dbContext.SaveChangesAsync(cancellationToken);

            return new GenericResponse<ReturnResponseDto>
            {
                Success = true,
                Message = "Dispute escalated to platform administrators for arbitration.",
                Content = returnRequest.ToDto(returnRequest.Order)
            };
        }
    }
}
