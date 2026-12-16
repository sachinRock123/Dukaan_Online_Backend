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
    public class ReceiveAndRefundCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService,
        IRazorpayService razorpayService)
        : IRequestHandler<ReceiveAndRefundCommand, GenericResponse<ReturnResponseDto>>
    {
        public async Task<GenericResponse<ReturnResponseDto>> Handle(ReceiveAndRefundCommand command, CancellationToken cancellationToken)
        {
            var id = command.ReturnRequestId;
            var request = command.Request;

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

            if (returnRequest.Status == ReturnStatus.Refunded)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "This return has already been refunded."
                };
            }

            // 1. Replenish product variant inventory atomically
            foreach (var item in returnRequest.ReturnItems)
            {
                ProductVariant? variant = null;
                if (item.ProductVariantId.HasValue && item.ProductVariantId.Value > 0)
                {
                    variant = await dbContext.ProductVariants
                        .FirstOrDefaultAsync(v => v.ProductVariantId == item.ProductVariantId.Value, cancellationToken);
                }

                if (variant == null)
                {
                    variant = await dbContext.ProductVariants
                        .FirstOrDefaultAsync(v => v.ProductId == item.ProductId, cancellationToken);
                }

                if (variant != null)
                {
                    variant.Inventory += item.Quantity;
                }
            }

            // 2. Process digital refund via Razorpay
            var paymentId = returnRequest.Order?.PaymentId ?? string.Empty;
            var refundRes = await razorpayService.ProcessRefundAsync(
                paymentId,
                returnRequest.RefundAmount,
                $"Return #{id} for Order #{returnRequest.OrderId}",
                cancellationToken);

            returnRequest.Status = ReturnStatus.Refunded;
            returnRequest.RefundTransactionId = refundRes.RefundId;
            returnRequest.ReceivedAt = DateTime.UtcNow;
            returnRequest.ResolvedAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(request?.Notes))
            {
                returnRequest.MerchantNotes = request.Notes.Trim();
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Send refund notification email non-blocking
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
                            "Refunded",
                            $"Refund of ₹{returnRequest.RefundAmount:F2} processed (Ref: {returnRequest.RefundTransactionId}).",
                            returnRequest.RefundAmount);
                    }
                }
                catch { }
            });

            return new GenericResponse<ReturnResponseDto>
            {
                Success = true,
                Message = $"Garment received and refund of ₹{returnRequest.RefundAmount:F2} processed.",
                Content = returnRequest.ToDto(returnRequest.Order)
            };
        }
    }
}
