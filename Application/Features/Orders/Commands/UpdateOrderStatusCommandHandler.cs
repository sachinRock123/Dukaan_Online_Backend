using Application.Features.Orders.DTOs;
using Application.Features.Orders.Mappers;
using Application.Interfaces;
using Application.Interfaces.IEmailService;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Commands
{
    public class UpdateOrderStatusCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService)
        : IRequestHandler<UpdateOrderStatusCommand, GenericResponse<OrderResponse>>
    {
        private static readonly string[] ValidStatuses = ["Processing", "Dispatched", "In Transit", "Delivered", "Cancelled"];

        public async Task<GenericResponse<OrderResponse>> Handle(UpdateOrderStatusCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;
            var orderId = command.OrderId;

            if (request == null || string.IsNullOrWhiteSpace(request.Status))
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = "Status is required."
                };
            }

            var order = await dbContext.Order
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.ProductVariants)
                            .ThenInclude(variant => variant.Color)
                .Include(o => o.OrderItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.ProductVariants)
                            .ThenInclude(variant => variant.ProductVariantSizes)
                .FirstOrDefaultAsync(o => o.OrderId == orderId, cancellationToken);

            if (order == null)
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = "Order not found."
                };
            }

            var normalizedStatus = request.Status.Trim();
            if (!ValidStatuses.Any(v => v.Equals(normalizedStatus, StringComparison.OrdinalIgnoreCase)))
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = $"Invalid status '{normalizedStatus}'. Allowed: {string.Join(", ", ValidStatuses)}."
                };
            }

            var previousStatus = order.Status;

            if (normalizedStatus.Equals("Dispatched", StringComparison.OrdinalIgnoreCase))
            {
                order.Status = "Dispatched";
                order.ShippedAt = DateTime.UtcNow;
                if (!string.IsNullOrWhiteSpace(request.Courier)) order.Courier = request.Courier.Trim();
                if (!string.IsNullOrWhiteSpace(request.TrackingNumber)) order.TrackingNumber = request.TrackingNumber.Trim();
                if (request.EstimatedDeliveryDate.HasValue) order.EstimatedDeliveryDate = request.EstimatedDeliveryDate.Value;

                // Send dispatch email non-blocking
                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (order.Customer != null && !string.IsNullOrWhiteSpace(order.Customer.Email))
                        {
                            await emailService.SendOrderDispatchedEmail(
                                order.Customer.Email,
                                $"{order.Customer.FirstName} {order.Customer.LastName}".Trim(),
                                order.OrderId,
                                order.Courier ?? "Standard Express Logistics",
                                order.TrackingNumber ?? $"ST-{order.OrderId:D6}",
                                order.DeliveryAddress);
                        }
                    }
                    catch
                    {
                        // Non-blocking
                    }
                });
            }
            else if (normalizedStatus.Equals("Delivered", StringComparison.OrdinalIgnoreCase))
            {
                order.Status = "Delivered";
                order.DeliveredAt = DateTime.UtcNow;
            }
            else if (normalizedStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                if (order.Status.Equals("Delivered", StringComparison.OrdinalIgnoreCase))
                {
                    return new GenericResponse<OrderResponse>
                    {
                        Success = false,
                        Message = "Cannot cancel an order that has already been delivered."
                    };
                }

                if (order.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    return new GenericResponse<OrderResponse>
                    {
                        Success = false,
                        Message = "Order is already cancelled."
                    };
                }

                order.Status = "Cancelled";
                order.CancellationReason = string.IsNullOrWhiteSpace(request.Reason)
                    ? "Order cancelled by store operations."
                    : request.Reason.Trim();

                // Restore stock atomically
                foreach (var item in order.OrderItems)
                {
                    var variant = await dbContext.ProductVariants
                        .FirstOrDefaultAsync(v => v.ProductId == item.ProductId, cancellationToken);
                    if (variant != null)
                    {
                        variant.Inventory += item.Quantity;
                    }
                }

                // Send cancellation email non-blocking
                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (order.Customer != null && !string.IsNullOrWhiteSpace(order.Customer.Email))
                        {
                            await emailService.SendOrderCancelledEmail(
                                order.Customer.Email,
                                $"{order.Customer.FirstName} {order.Customer.LastName}".Trim(),
                                order.OrderId,
                                order.Total,
                                order.CancellationReason);
                        }
                    }
                    catch
                    {
                        // Non-blocking
                    }
                });
            }
            else
            {
                // Processing or In Transit
                order.Status = normalizedStatus;
                if (!string.IsNullOrWhiteSpace(request.Courier)) order.Courier = request.Courier.Trim();
                if (!string.IsNullOrWhiteSpace(request.TrackingNumber)) order.TrackingNumber = request.TrackingNumber.Trim();
                if (request.EstimatedDeliveryDate.HasValue) order.EstimatedDeliveryDate = request.EstimatedDeliveryDate.Value;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            return new GenericResponse<OrderResponse>
            {
                Success = true,
                Message = $"Order #{orderId} status successfully updated from '{previousStatus}' to '{order.Status}'.",
                Content = order.ToDto()
            };
        }
    }
}
