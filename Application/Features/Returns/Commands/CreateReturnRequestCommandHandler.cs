using Application.Features.Returns.DTOs;
using Application.Features.Returns.Mappers;
using Application.Interfaces;
using Application.Interfaces.IEmailService;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Returns.Commands
{
    public class CreateReturnRequestCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService)
        : IRequestHandler<CreateReturnRequestCommand, GenericResponse<ReturnResponseDto>>
    {
        public async Task<GenericResponse<ReturnResponseDto>> Handle(CreateReturnRequestCommand command, CancellationToken cancellationToken)
        {
            var customerId = command.CustomerId;
            var request = command.Request;

            if (request == null)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Return request cannot be null."
                };
            }

            var order = await dbContext.Order
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == request.OrderId, cancellationToken);

            if (order == null)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Order not found."
                };
            }

            if (order.CustomerId != customerId)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Forbidden: Cannot request return for another customer's order."
                };
            }

            if (!string.Equals(order.Status, "Delivered", StringComparison.OrdinalIgnoreCase))
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Returns can only be requested for orders in 'Delivered' status."
                };
            }

            // Enforce 15-day return window from DeliveredAt or OrderDate
            var deliveryDate = order.DeliveredAt ?? order.OrderDate;
            if (deliveryDate.AddDays(15) < DateTime.UtcNow)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "The 15-day return window for this order has expired."
                };
            }

            // Check if active return already exists for this order
            var existingReturn = await dbContext.ReturnRequests
                .FirstOrDefaultAsync(r => r.OrderId == request.OrderId &&
                                          r.Status != ReturnStatus.Rejected &&
                                          r.Status != ReturnStatus.DisputeResolved, cancellationToken);
            if (existingReturn != null)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = $"An active return request (#{existingReturn.ReturnRequestId}) already exists for this order."
                };
            }

            if (request.Items == null || request.Items.Count == 0)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Please select at least one item to return."
                };
            }

            var returnType = request.ReturnType == 2 ? ReturnType.Exchange : ReturnType.Refund;
            decimal totalRefund = 0;
            var returnItems = new List<ReturnRequestItem>();

            foreach (var itemReq in request.Items)
            {
                var orderItem = order.OrderItems.FirstOrDefault(oi => oi.OrderItemId == itemReq.OrderItemId || oi.ProductId == itemReq.OrderItemId);
                if (orderItem == null) continue;

                var qty = Math.Min(itemReq.Quantity > 0 ? itemReq.Quantity : 1, orderItem.Quantity);
                var itemTotal = orderItem.Price * qty;
                totalRefund += itemTotal;

                returnItems.Add(new ReturnRequestItem
                {
                    OrderItemId = orderItem.OrderItemId,
                    ProductId = orderItem.ProductId,
                    ProductVariantId = itemReq.ProductVariantId,
                    Quantity = qty,
                    UnitPrice = orderItem.Price
                });
            }

            if (returnItems.Count == 0)
            {
                return new GenericResponse<ReturnResponseDto>
                {
                    Success = false,
                    Message = "Invalid items specified for return."
                };
            }

            var returnRequest = new ReturnRequest
            {
                TenantId = order.TenantId,
                OrderId = order.OrderId,
                CustomerId = customerId,
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Fit or Sizing Issue" : request.Reason.Trim(),
                CustomerNotes = request.CustomerNotes?.Trim(),
                ProofImageUrl = request.ProofImageUrl?.Trim(),
                ReturnType = returnType,
                Status = ReturnStatus.Requested,
                RefundAmount = totalRefund,
                ExchangeSizeRequested = request.ExchangeSizeRequested?.Trim(),
                RequestedAt = DateTime.UtcNow,
                ReturnItems = returnItems
            };

            dbContext.ReturnRequests.Add(returnRequest);
            await dbContext.SaveChangesAsync(cancellationToken);

            // Send confirmation email asynchronously
            _ = Task.Run(async () =>
            {
                try
                {
                    if (order.Customer != null && !string.IsNullOrWhiteSpace(order.Customer.Email))
                    {
                        var custName = $"{order.Customer.FirstName} {order.Customer.LastName}".Trim();
                        await emailService.SendReturnRequestedEmail(
                            order.Customer.Email,
                            custName,
                            order.OrderId,
                            returnRequest.ReturnRequestId,
                            returnRequest.Reason,
                            returnRequest.RefundAmount);
                    }
                }
                catch
                {
                    // Non-blocking
                }
            });

            return new GenericResponse<ReturnResponseDto>
            {
                Success = true,
                Message = "Return request submitted successfully.",
                Content = returnRequest.ToDto(order)
            };
        }
    }
}
