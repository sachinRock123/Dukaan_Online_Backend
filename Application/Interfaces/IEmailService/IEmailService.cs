using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces.IEmailService
{
    public class OrderItemEmailDto
    {
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public string? ColorName { get; set; }
        public string? SizeName { get; set; }
    }

    public class LowStockAlertItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int ProductVariantId { get; set; }
        public string? ColorName { get; set; }
        public string? SizeName { get; set; }
        public int CurrentInventory { get; set; }
        public decimal Price { get; set; }
    }

    public interface IEmailService
    {
        Task SendResetPasswordEmail(string toEmail, string resetLink);
        Task SendOrderConfirmationEmail(string toEmail, string customerName, int orderId, decimal total, string? deliveryAddress, List<OrderItemEmailDto> items);
        Task SendOrderDispatchedEmail(string toEmail, string customerName, int orderId, string courier, string trackingNumber, string? deliveryAddress);
        Task SendOrderCancelledEmail(string toEmail, string customerName, int orderId, decimal refundAmount, string? reason);
        Task SendLowStockAlertEmail(string toEmail, string storeName, List<LowStockAlertItemDto> lowStockItems);
        Task SendReturnRequestedEmail(string toEmail, string customerName, int orderId, int returnRequestId, string reason, decimal amount);
        Task SendReturnStatusUpdatedEmail(string toEmail, string customerName, int orderId, int returnRequestId, string newStatus, string? note, decimal refundAmount);
    }

}
