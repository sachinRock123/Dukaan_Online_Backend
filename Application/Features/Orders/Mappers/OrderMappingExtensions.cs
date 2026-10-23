using Application.Features.Orders.DTOs;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Application.Features.Orders.Mappers
{
    public static class OrderMappingExtensions
    {
        public static OrderResponse ToDto(this Order order)
        {
            var customerName = order.Customer != null
                ? $"{order.Customer.FirstName} {order.Customer.LastName}".Trim()
                : null;

            if (string.IsNullOrWhiteSpace(customerName))
            {
                customerName = order.Customer?.UserName;
            }

            return new OrderResponse
            {
                OrderId = order.OrderId,
                CustomerId = order.CustomerId,
                CustomerName = customerName,
                CustomerEmail = order.Customer?.Email,
                CustomerPhone = order.Customer?.PhoneNumber,
                OrderDate = order.OrderDate,
                Total = order.Total,
                Subtotal = order.Subtotal,
                ShippingCost = order.ShippingCost,
                Tax = order.Tax,
                Status = order.Status,
                DeliveryAddress = order.DeliveryAddress,
                RazorpayOrderId = order.RazorpayOrderId,
                PaymentId = order.PaymentId,
                Currency = order.Currency,
                TrackingNumber = order.TrackingNumber,
                Courier = order.Courier,
                ShippedAt = order.ShippedAt,
                DeliveredAt = order.DeliveredAt,
                EstimatedDeliveryDate = order.EstimatedDeliveryDate,
                CancellationReason = order.CancellationReason,
                CouponCode = order.CouponCode,
                Discount = order.Discount,
                Items = order.OrderItems.Select(ToItemDto).ToList()
            };
        }

        public static OrderItemResponse ToItemDto(this OrderItem item)
        {
            var variant = item.Product?.ProductVariants?.FirstOrDefault();

            return new OrderItemResponse
            {
                ProductId = item.ProductId,
                ProductVariantId = variant?.ProductVariantId,
                ProductName = item.Product?.Name ?? $"Item #{item.ProductId}",
                ProductDescription = item.Product?.Description,
                Quantity = item.Quantity,
                Price = item.Price,
                ColorName = variant?.Color?.ColorName,
                SizeName = variant?.ProductVariantSizes?.FirstOrDefault()?.SizeId.ToString(),
                ImageUrl = variant?.Image?.FirstOrDefault()
            };
        }

        public static OrderTrackingResponse BuildTrackingResponse(this Order order)
        {
            var status = order.Status ?? "Paid";
            var isCancelled = status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase);

            var currentStageIndex = isCancelled
                ? -1
                : status.ToLowerInvariant() switch
                {
                    "paid" or "placed" or "pending" => 0,
                    "processing" => 1,
                    "dispatched" or "shipped" => 2,
                    "in transit" or "intransit" => 3,
                    "delivered" => 4,
                    _ => 0
                };

            var milestones = new List<TrackingMilestone>
            {
                new()
                {
                    Key = "placed",
                    Title = "Order Placed",
                    Description = "Your order was confirmed and payment verified.",
                    Timestamp = order.OrderDate,
                    IsCompleted = currentStageIndex >= 0,
                    IsCurrent = currentStageIndex == 0
                },
                new()
                {
                    Key = "processing",
                    Title = "Processing & Quality Check",
                    Description = "Your apparel items are picked, packaged, and inspected.",
                    Timestamp = currentStageIndex >= 1 ? order.OrderDate.AddHours(2) : null,
                    IsCompleted = currentStageIndex >= 1,
                    IsCurrent = currentStageIndex == 1
                },
                new()
                {
                    Key = "dispatched",
                    Title = "Dispatched",
                    Description = string.IsNullOrWhiteSpace(order.Courier)
                        ? "Package handed over to carrier."
                        : $"Handed over to {order.Courier} (AWB: {order.TrackingNumber ?? "Pending"}).",
                    Timestamp = order.ShippedAt,
                    IsCompleted = currentStageIndex >= 2,
                    IsCurrent = currentStageIndex == 2
                },
                new()
                {
                    Key = "in_transit",
                    Title = "In Transit",
                    Description = "Package is moving between regional logistics hubs.",
                    Timestamp = currentStageIndex >= 3 ? (order.ShippedAt?.AddHours(12) ?? DateTime.UtcNow) : null,
                    IsCompleted = currentStageIndex >= 3,
                    IsCurrent = currentStageIndex == 3
                },
                new()
                {
                    Key = "delivered",
                    Title = "Delivered",
                    Description = "Package delivered to shipping destination.",
                    Timestamp = order.DeliveredAt,
                    IsCompleted = currentStageIndex >= 4,
                    IsCurrent = currentStageIndex == 4
                }
            };

            return new OrderTrackingResponse
            {
                OrderId = order.OrderId,
                CurrentStatus = status,
                Courier = order.Courier,
                TrackingNumber = order.TrackingNumber,
                OrderDate = order.OrderDate,
                ShippedAt = order.ShippedAt,
                DeliveredAt = order.DeliveredAt,
                EstimatedDeliveryDate = order.EstimatedDeliveryDate ?? (order.ShippedAt.HasValue ? order.ShippedAt.Value.AddDays(3) : order.OrderDate.AddDays(4)),
                CancellationReason = order.CancellationReason,
                Milestones = milestones
            };
        }
    }
}
