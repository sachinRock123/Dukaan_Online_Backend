using System;
using System.Collections.Generic;

namespace Application.Features.Orders.DTOs
{
    public class OrderResponse
    {
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal Total { get; set; }
        public decimal Subtotal { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal Tax { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? DeliveryAddress { get; set; }
        public string? RazorpayOrderId { get; set; }
        public string? PaymentId { get; set; }
        public string? Currency { get; set; }
        public string? TrackingNumber { get; set; }
        public string? Courier { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? EstimatedDeliveryDate { get; set; }
        public string? CancellationReason { get; set; }
        public string? CouponCode { get; set; }
        public decimal Discount { get; set; }
        public List<OrderItemResponse> Items { get; set; } = [];
    }

    public class OrderItemResponse
    {
        public int ProductId { get; set; }
        public int? ProductVariantId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductDescription { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public string? ColorName { get; set; }
        public string? SizeName { get; set; }
        public string? ImageUrl { get; set; }
    }
}
