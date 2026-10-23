using System.Collections.Generic;

namespace Application.Features.Cart.DTOs
{
    public class CartCheckoutValidationItem
    {
        public int CartId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int RequestedQuantity { get; set; }
        public int AvailableStock { get; set; }
        public decimal CurrentPrice { get; set; }
        public bool IsAvailable { get; set; }
        public string Status { get; set; } = "Available"; // "Available", "OutOfStock", "InsufficientStock", "NotFound"
        public string Message { get; set; } = string.Empty;
    }

    public class CartCheckoutValidationResponse
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<CartCheckoutValidationItem> Items { get; set; } = new();
    }

    public class ValidateCartCheckoutRequest
    {
        public int CustomerId { get; set; }
    }
}
