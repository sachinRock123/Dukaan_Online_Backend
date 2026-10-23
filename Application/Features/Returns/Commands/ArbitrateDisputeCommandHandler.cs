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
    public class ArbitrateDisputeCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService,
        IRazorpayService razorpayService)
        : IRequestHandler<ArbitrateDisputeCommand, GenericResponse<ReturnResponseDto>>
    {
        public async Task<GenericResponse<ReturnResponseDto>> Handle(ArbitrateDisputeCommand command, CancellationToken cancellationToken)
        {
            var id = command.ReturnRequestId;
            var request = command.Request;

            if (request == null)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Arbitration request cannot be null."
                };
            }

            var returnRequest = await dbContext.ReturnRequests
                .Include(r => r.Order)
                    .ThenInclude(o => o.Customer)
                .Include(r => r.ReturnItems)
                .FirstOrDefaultAsync(r => r.ReturnRequestId == id, cancellationToken);

            if (returnRequest == null)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Return request not found."
                };
            }

            if (returnRequest.Status != ReturnStatus.Disputed)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Only disputed requests can be arbitrated."
                };
            }

            returnRequest.AdminNotes = request.DecisionNotes.Trim();
            returnRequest.ResolvedAt = DateTime.UtcNow;

            if (string.Equals(request.Decision, "Refund", StringComparison.OrdinalIgnoreCase))
            {
                // Admin grants refund: replenish inventory
                foreach (var item in returnRequest.ReturnItems)
                {
                    var variant = await dbContext.ProductVariants
                        .FirstOrDefaultAsync(v => v.ProductId == item.ProductId, cancellationToken);
                    if (variant != null)
                    {
                        variant.Inventory += item.Quantity;
                    }
                }

                var paymentId = returnRequest.Order?.PaymentId ?? string.Empty;
                var refundRes = await razorpayService.ProcessRefundAsync(
                    paymentId,
                    returnRequest.RefundAmount,
                    $"Admin Dispute Arbitration Refund for #{id}",
                    cancellationToken);

                returnRequest.Status = ReturnStatus.Refunded;
                returnRequest.RefundTransactionId = refundRes.RefundId;
            }
            else
            {
                // Admin upholds rejection
                returnRequest.Status = ReturnStatus.DisputeResolved;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Send arbitration result email non-blocking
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
                            returnRequest.Status.ToString(),
                            $"Platform Arbitration Decision: {returnRequest.AdminNotes}",
                            returnRequest.RefundAmount);
                    }
                }
                catch { }
            });

            return new GenericResponse<ReturnResponseDto>
            {
                Success = true,
                Message = $"Dispute resolved by platform administration: {returnRequest.Status}.",
                Content = returnRequest.ToDto(returnRequest.Order)
            };
        }
    }
}
