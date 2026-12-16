using Application.Features.Orders.DTOs;
using Application.Features.Orders.Mappers;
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

namespace Application.Features.Orders.Commands
{
    public class CreateOrderCommandHandler(
        IApplicationDbcontext dbContext,
        IEmailService emailService) 
        : IRequestHandler<CreateOrderCommand, GenericResponse<OrderResponse>>
    {
        public async Task<GenericResponse<OrderResponse>> Handle(CreateOrderCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;
            var customerId = command.CustomerId;

            if (request == null)
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = "Order request cannot be null."
                };
            }

            if (request.CustomerId != customerId)
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = "Forbidden: Cannot place order for another customer account."
                };
            }

            if (request.Items == null || request.Items.Count == 0 || request.Total < 0)
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = "Order details are invalid."
                };
            }

            // 1. Payment Idempotency Guard: prevent duplicate orders on retry or refresh
            if (!string.IsNullOrWhiteSpace(request.PaymentId))
            {
                var existingOrderByPayment = await dbContext.Order
                    .IgnoreQueryFilters()
                    .Include(item => item.Customer)
                    .Include(item => item.OrderItems)
                        .ThenInclude(item => item.Product)
                            .ThenInclude(product => product.ProductVariants)
                                .ThenInclude(variant => variant.Color)
                    .Include(item => item.OrderItems)
                        .ThenInclude(item => item.Product)
                            .ThenInclude(product => product.ProductVariants)
                                .ThenInclude(variant => variant.ProductVariantSizes)
                    .FirstOrDefaultAsync(o => o.PaymentId == request.PaymentId.Trim() && o.CustomerId == customerId, cancellationToken);

                if (existingOrderByPayment != null)
                {
                    return new GenericResponse<OrderResponse>
                    {
                        Success = true,
                        Message = "Order already placed successfully (Idempotent).",
                        Content = existingOrderByPayment.ToDto()
                    };
                }
            }

            var productIds = request.Items.Select(item => item.ProductId).Distinct().ToList();
            var products = await dbContext.Product
                .IgnoreQueryFilters()
                .Where(product => productIds.Contains(product.ProductId))
                .ToDictionaryAsync(product => product.ProductId, cancellationToken);

            if (products.Count != productIds.Count)
            {
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = "One or more order products were not found."
                };
            }

            using var transaction = await dbContext.BeginTransactionAsync(cancellationToken);
            try
            {
                var variantIds = request.Items
                    .Where(item => item.ProductVariantId.HasValue && item.ProductVariantId.Value > 0)
                    .Select(item => item.ProductVariantId!.Value)
                    .Distinct()
                    .ToList();

                var variants = await dbContext.ProductVariants
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(v => variantIds.Contains(v.ProductVariantId) || productIds.Contains(v.ProductId))
                    .ToListAsync(cancellationToken);

                // Verify stock availability and decrement atomically via SQL
                foreach (var item in request.Items)
                {
                    ProductVariant? targetVariant = null;
                    if (item.ProductVariantId.HasValue && item.ProductVariantId.Value > 0)
                    {
                        targetVariant = variants.FirstOrDefault(v => v.ProductVariantId == item.ProductVariantId.Value);
                    }

                    targetVariant ??= variants.FirstOrDefault(v => v.ProductId == item.ProductId);

                    if (targetVariant == null)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return new GenericResponse<OrderResponse>
                        {
                            Success = false,
                            Message = $"No product variant found for product ID {item.ProductId}."
                        };
                    }

                    // Concurrency-safe atomic database-level decrement
                    int affectedRows = 0;
                    if (dbContext.Database.IsRelational())
                    {
                        affectedRows = await dbContext.Database.ExecuteSqlInterpolatedAsync(
                            $"UPDATE ProductVariants SET Inventory = Inventory - {item.Quantity} WHERE ProductVariantId = {targetVariant.ProductVariantId} AND Inventory >= {item.Quantity}",
                            cancellationToken);
                    }
                    else
                    {
                        var trackedVariant = await dbContext.ProductVariants.FindAsync(new object[] { targetVariant.ProductVariantId }, cancellationToken);
                        if (trackedVariant != null && trackedVariant.Inventory >= item.Quantity)
                        {
                            trackedVariant.Inventory -= item.Quantity;
                            affectedRows = 1;
                        }
                    }

                    if (affectedRows == 0)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        var productName = products.TryGetValue(item.ProductId, out var prod) ? prod.Name : $"Product #{item.ProductId}";
                        return new GenericResponse<OrderResponse>
                        {
                            Success = false,
                            Message = $"Insufficient stock for '{productName}'. Available: {targetVariant.Inventory}, Requested: {item.Quantity}."
                        };
                    }

                    // Record immutable SaleStockOut transaction in ledger
                    var itemTenantId = products.TryGetValue(item.ProductId, out var pObj) ? pObj.TenantId : 1;
                    var newStock = targetVariant.Inventory - item.Quantity;
                    var saleTx = new InventoryTransaction
                    {
                        TenantId = itemTenantId,
                        ProductVariantId = targetVariant.ProductVariantId,
                        TransactionType = InventoryTransactionType.SaleStockOut,
                        QuantityDelta = -item.Quantity,
                        ResultingStock = newStock >= 0 ? newStock : 0,
                        UnitCostPrice = targetVariant.CostPrice > 0 ? targetVariant.CostPrice : (pObj?.CostPrice ?? 0),
                        ReferenceNumber = !string.IsNullOrWhiteSpace(request.PaymentId) ? $"ORD-{request.PaymentId.Trim()}" : $"ORD-{DateTime.UtcNow.Ticks}",
                        Notes = $"Order sale decrement (Qty: {item.Quantity})",
                        RecordedByUserId = customerId,
                        CreatedAt = DateTime.UtcNow
                    };
                    await dbContext.InventoryTransactions.AddAsync(saleTx, cancellationToken);
                }

                var primaryTenantId = products.Values.FirstOrDefault()?.TenantId ?? 0;

                var order = new Order
                {
                    CustomerId = customerId,
                    TenantId = primaryTenantId > 0 ? primaryTenantId : 1,
                    OrderDate = DateTime.UtcNow,
                    Total = request.Total,
                    Subtotal = request.Subtotal,
                    ShippingCost = request.ShippingCost,
                    Tax = request.Tax,
                    Status = string.IsNullOrWhiteSpace(request.Status) ? "Paid" : request.Status.Trim(),
                    DeliveryAddress = request.DeliveryAddress?.Trim(),
                    RazorpayOrderId = request.RazorpayOrderId?.Trim(),
                    PaymentId = request.PaymentId?.Trim(),
                    Currency = string.IsNullOrWhiteSpace(request.Currency) ? "INR" : request.Currency.Trim(),
                    CouponCode = request.CouponCode?.Trim(),
                    Discount = request.Discount,
                    OrderItems = request.Items.Select(item => new OrderItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        Price = item.Price
                    }).ToList()
                };

                // Increment coupon usage if applied
                if (!string.IsNullOrWhiteSpace(request.CouponCode))
                {
                    var coupon = await dbContext.Coupons
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(c => c.Code == request.CouponCode.Trim(), cancellationToken);
                    if (coupon != null)
                    {
                        coupon.TimesUsed += 1;
                    }
                }

                dbContext.Order.Add(order);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                var savedOrder = await dbContext.Order
                    .IgnoreQueryFilters()
                    .Include(item => item.Customer)
                    .Include(item => item.OrderItems)
                        .ThenInclude(item => item.Product)
                            .ThenInclude(product => product.ProductVariants)
                                .ThenInclude(variant => variant.Color)
                    .Include(item => item.OrderItems)
                        .ThenInclude(item => item.Product)
                            .ThenInclude(product => product.ProductVariants)
                                .ThenInclude(variant => variant.ProductVariantSizes)
                    .FirstAsync(item => item.OrderId == order.OrderId, cancellationToken);

                // Prepare email parameters synchronously before returning/scheduling background task to avoid EF Core DbContext multi-thread concurrency / disposal issues
                var customerEmail = savedOrder.Customer?.Email;
                var customerName = $"{savedOrder.Customer?.FirstName} {savedOrder.Customer?.LastName}".Trim();
                if (string.IsNullOrWhiteSpace(customerEmail))
                {
                    var cust = await dbContext.Customer.FindAsync(new object[] { customerId }, cancellationToken);
                    customerEmail = cust?.Email;
                    customerName = $"{cust?.FirstName} {cust?.LastName}".Trim();
                }

                if (!string.IsNullOrWhiteSpace(customerEmail))
                {
                    var orderId = savedOrder.OrderId;
                    var orderTotal = savedOrder.Total;
                    var deliveryAddress = savedOrder.DeliveryAddress;
                    var emailItems = savedOrder.OrderItems.Select(i => new OrderItemEmailDto
                    {
                        ProductName = i.Product?.Name ?? $"Item #{i.ProductId}",
                        Quantity = i.Quantity,
                        Price = i.Price,
                        ColorName = i.Product?.ProductVariants?.FirstOrDefault()?.Color?.ColorName,
                        SizeName = i.Product?.ProductVariants?.FirstOrDefault()?.ProductVariantSizes?.FirstOrDefault()?.SizeId.ToString()
                    }).ToList();

                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await emailService.SendOrderConfirmationEmail(
                                customerEmail,
                                customerName,
                                orderId,
                                orderTotal,
                                deliveryAddress,
                                emailItems);
                        }
                        catch
                        {
                            // Non-blocking
                        }
                    });
                }

                return new GenericResponse<OrderResponse>
                {
                    Success = true,
                    Message = "Order saved successfully.",
                    Content = savedOrder.ToDto()
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new GenericResponse<OrderResponse>
                {
                    Success = false,
                    Message = "An error occurred while placing the order: " + ex.Message
                };
            }
        }
    }
}
