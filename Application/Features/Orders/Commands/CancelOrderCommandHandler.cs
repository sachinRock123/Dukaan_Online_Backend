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
    public class CancelOrderCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService)
        : IRequestHandler<CancelOrderCommand, GenericResponse<OrderResponse>>
    {
        private static readonly string[] CancellableStatuses = ["Paid", "Placed", "Pending", "Processing"];

        public async Task<GenericResponse<OrderResponse>> Handle(CancelOrderCommand command, CancellationToken cancellationToken)
        {
            var orderId = command.OrderId;
            var customerId = command.CustomerId;
            var isStaff = command.IsStaff;
            var request = command.Request;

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

            if (!isStaff && order.CustomerId != customerId)
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = "Forbidden: Cannot cancel another customer's order."
                };
            }

            if (!CancellableStatuses.Any(s => s.Equals(order.Status, StringComparison.OrdinalIgnoreCase)))
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = $"Order cannot be cancelled in '{order.Status}' status. Contact customer support."
                };
            }

            order.Status = "Cancelled";
            order.CancellationReason = string.IsNullOrWhiteSpace(request?.Reason)
                ? (isStaff ? "Cancelled by store operations." : "Cancelled by customer request.")
                : request.Reason.Trim();

            // Restore variant stock and record ReturnRestock ledger entry
            foreach (var item in order.OrderItems)
            {
                var variant = await dbContext.ProductVariants
                    .FirstOrDefaultAsync(v => v.ProductId == item.ProductId, cancellationToken);
                if (variant != null)
                {
                    variant.Inventory += item.Quantity;

                    var restockTx = new Domain.Entities.InventoryTransaction
                    {
                        TenantId = order.TenantId,
                        ProductVariantId = variant.ProductVariantId,
                        TransactionType = Domain.Entities.InventoryTransactionType.ReturnRestock,
                        QuantityDelta = item.Quantity,
                        ResultingStock = variant.Inventory,
                        UnitCostPrice = variant.CostPrice,
                        ReferenceNumber = $"ORD-CANCEL-{order.OrderId}",
                        Notes = $"Restock from cancelled order #{order.OrderId}. Reason: {order.CancellationReason}",
                        RecordedByUserId = customerId,
                        CreatedAt = DateTime.UtcNow
                    };
                    await dbContext.InventoryTransactions.AddAsync(restockTx, cancellationToken);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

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

            return new GenericResponse<OrderResponse>
            {
                Success = true,
                Message = $"Order #{orderId} has been successfully cancelled and stock restored.",
                Content = order.ToDto()
            };
        }
    }
}
