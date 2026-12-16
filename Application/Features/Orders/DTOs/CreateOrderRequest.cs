using System.Collections.Generic;

namespace Application.Features.Orders.DTOs
{
    public class CreateOrderRequest
    {
        public int CustomerId { get; set; }
        public decimal Total { get; set; }
        public decimal Subtotal { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal Tax { get; set; }
        public string? Status { get; set; }
        public string? DeliveryAddress { get; set; }
        public string? RazorpayOrderId { get; set; }
        public string? PaymentId { get; set; }
        public string? Currency { get; set; }
        public string? CouponCode { get; set; }
        public decimal Discount { get; set; }
        public List<CreateOrderItemRequest> Items { get; set; } = [];
    }

    public class CreateOrderItemRequest
    {
        public int ProductId { get; set; }
        public int? ProductVariantId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }
}
