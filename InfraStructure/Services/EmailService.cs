using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Application.Interfaces.IEmailService;

namespace InfraStructure.Services
{
    public class EmailService:IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendResetPasswordEmail(string toEmail, string resetLink)
        {
            try
            {
                var smtpServer = _configuration["EmailSettings:SmtpServer"];
                var port = int.Parse(_configuration["EmailSettings:Port"] ?? string.Empty);
                var username = _configuration["EmailSettings:Username"];
                var password = _configuration["EmailSettings:Password"];
                var fromEmail = _configuration["EmailSettings:From"];

                var body = $@"
        <html>
        <head>
          <style>
            .container {{
              font-family: Arial, sans-serif;
              max-width: 600px;
              margin: auto;
              border: 1px solid #e0e0e0;
              padding: 20px;
              background-color: #fafafa;
              border-radius: 8px;
            }}
            .header {{
              text-align: center;
              padding-bottom: 10px;
            }}
            .btn {{
              display: inline-block;
              padding: 12px 20px;
              margin-top: 20px;
              font-size: 16px;
              font-weight: bold;
              color: #ffffff;
              background-color: #007bff;
              text-decoration: none;
              border-radius: 5px;
            }}
            .footer {{
              font-size: 12px;
              color: #777;
              margin-top: 30px;
              text-align: center;
            }}
          </style>
        </head>
        <body>
          <div class='container'>
            <div class='header'>
              <h2>Password Reset Request</h2>
            </div>
            <p>Hi there,</p>
            <p>We received a request to reset the password for your account. 
               Click the button below to set a new password:</p>
            
            <div style='text-align:center;'>
              <a href='{resetLink}' class='btn'>Reset Password</a>
            </div>

            <div class='footer'>
              <p>© {DateTime.UtcNow.Year} Style Thread. All rights reserved.</p>
            </div>
          </div>
        </body>
        </html>";

                await SendEmailAsync(toEmail, "Reset Your Password", body);
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task SendOrderConfirmationEmail(
            string toEmail,
            string customerName,
            int orderId,
            decimal total,
            string? deliveryAddress,
            List<OrderItemEmailDto> items)
        {
            try
            {
                var itemRows = new StringBuilder();
                foreach (var item in items)
                {
                    var variantDesc = string.Join(" / ", new[] { item.ColorName, item.SizeName }.Where(s => !string.IsNullOrEmpty(s)));
                    itemRows.Append($@"
                    <tr>
                      <td style='padding: 10px; border-bottom: 1px solid #eee;'>
                        <strong>{WebUtility.HtmlEncode(item.ProductName)}</strong>
                        {(string.IsNullOrEmpty(variantDesc) ? "" : $"<br/><span style='color: #666; font-size: 12px;'>{WebUtility.HtmlEncode(variantDesc)}</span>")}
                      </td>
                      <td style='padding: 10px; border-bottom: 1px solid #eee; text-align: center;'>{item.Quantity}</td>
                      <td style='padding: 10px; border-bottom: 1px solid #eee; text-align: right;'>₹{item.Price:F2}</td>
                      <td style='padding: 10px; border-bottom: 1px solid #eee; text-align: right;'><strong>₹{(item.Price * item.Quantity):F2}</strong></td>
                    </tr>");
                }

                var body = $@"
                <html>
                <head>
                  <style>
                    body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background-color: #f8fafc; margin: 0; padding: 20px; }}
                    .card {{ max-width: 600px; margin: auto; background: #ffffff; border-radius: 8px; border: 1px solid #e2e8f0; overflow: hidden; }}
                    .header {{ background: #0f172a; color: #ffffff; padding: 24px; text-align: center; }}
                    .header h1 {{ margin: 0; font-size: 20px; font-weight: 700; }}
                    .content {{ padding: 24px; color: #334155; font-size: 14px; line-height: 1.6; }}
                    .badge {{ display: inline-block; padding: 4px 10px; background: #dcfce7; color: #166534; font-weight: 700; border-radius: 4px; font-size: 12px; }}
                    table {{ width: 100%; border-collapse: collapse; margin-top: 16px; margin-bottom: 16px; }}
                    th {{ background: #f1f5f9; padding: 10px; text-align: left; font-size: 12px; color: #475569; }}
                    .total-box {{ background: #f8fafc; padding: 14px; border-radius: 6px; text-align: right; font-size: 16px; margin-top: 12px; }}
                    .footer {{ background: #f8fafc; padding: 16px; text-align: center; font-size: 12px; color: #94a3b8; border-top: 1px solid #e2e8f0; }}
                  </style>
                </head>
                <body>
                  <div class='card'>
                    <div class='header'>
                      <h1>Order Confirmed!</h1>
                      <p style='margin: 4px 0 0; color: #94a3b8;'>Thank you for shopping with Style Thread</p>
                    </div>
                    <div class='content'>
                      <p>Hi <strong>{WebUtility.HtmlEncode(customerName)}</strong>,</p>
                      <p>Your order <strong>#{orderId}</strong> has been received and verified. Our fulfillment center is currently preparing your items.</p>
                      
                      <div style='margin-bottom: 16px;'>
                        <span class='badge'>Status: Confirmed & Paid</span>
                      </div>

                      <table>
                        <thead>
                          <tr>
                            <th>Product</th>
                            <th style='text-align: center;'>Qty</th>
                            <th style='text-align: right;'>Price</th>
                            <th style='text-align: right;'>Total</th>
                          </tr>
                        </thead>
                        <tbody>
                          {itemRows}
                        </tbody>
                      </table>

                      <div class='total-box'>
                        <span>Total Paid: </span><strong style='font-size: 18px; color: #0f172a;'>₹{total:F2}</strong>
                      </div>

                      {(string.IsNullOrWhiteSpace(deliveryAddress) ? "" : $"<p style='margin-top: 20px;'><strong>Shipping Destination:</strong><br/>{WebUtility.HtmlEncode(deliveryAddress)}</p>")}
                    </div>
                    <div class='footer'>
                      <p>© {DateTime.UtcNow.Year} Style Thread. All rights reserved.</p>
                    </div>
                  </div>
                </body>
                </html>";

                await SendEmailAsync(toEmail, $"Order Confirmed: #{orderId} - Style Thread", body);
            }
            catch (Exception)
            {
                // Non-blocking for orders
            }
        }

        public async Task SendOrderDispatchedEmail(
            string toEmail,
            string customerName,
            int orderId,
            string courier,
            string trackingNumber,
            string? deliveryAddress)
        {
            try
            {
                var body = $@"
                <html>
                <head>
                  <style>
                    body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background-color: #f8fafc; margin: 0; padding: 20px; }}
                    .card {{ max-width: 600px; margin: auto; background: #ffffff; border-radius: 8px; border: 1px solid #e2e8f0; overflow: hidden; }}
                    .header {{ background: #2563eb; color: #ffffff; padding: 24px; text-align: center; }}
                    .content {{ padding: 24px; color: #334155; font-size: 14px; line-height: 1.6; }}
                    .track-box {{ background: #eff6ff; border: 1px solid #bfdbfe; padding: 16px; border-radius: 8px; margin: 16px 0; }}
                    .footer {{ background: #f8fafc; padding: 16px; text-align: center; font-size: 12px; color: #94a3b8; border-top: 1px solid #e2e8f0; }}
                  </style>
                </head>
                <body>
                  <div class='card'>
                    <div class='header'>
                      <h1 style='margin: 0; font-size: 20px;'>Your Order is on the Way!</h1>
                      <p style='margin: 4px 0 0; color: #dbeafe;'>Order #{orderId} has been dispatched</p>
                    </div>
                    <div class='content'>
                      <p>Hi <strong>{WebUtility.HtmlEncode(customerName)}</strong>,</p>
                      <p>Great news! Your package has been handed over to our courier partner and is en route to you.</p>

                      <div class='track-box'>
                        <p style='margin: 0 0 6px;'><strong>Courier Partner:</strong> {WebUtility.HtmlEncode(courier)}</p>
                        <p style='margin: 0;'><strong>Tracking / AWB Number:</strong> <span style='font-family: monospace; font-size: 15px; font-weight: 700; color: #1d4ed8;'>{WebUtility.HtmlEncode(trackingNumber)}</span></p>
                      </div>

                      {(string.IsNullOrWhiteSpace(deliveryAddress) ? "" : $"<p><strong>Shipping Address:</strong><br/>{WebUtility.HtmlEncode(deliveryAddress)}</p>")}
                      <p>You can track the progress of your delivery directly in your Style Thread profile.</p>
                    </div>
                    <div class='footer'>
                      <p>© {DateTime.UtcNow.Year} Style Thread. All rights reserved.</p>
                    </div>
                  </div>
                </body>
                </html>";

                await SendEmailAsync(toEmail, $"Your Order #{orderId} has been Dispatched! - Style Thread", body);
            }
            catch (Exception)
            {
                // Non-blocking
            }
        }

        public async Task SendOrderCancelledEmail(
            string toEmail,
            string customerName,
            int orderId,
            decimal refundAmount,
            string? reason)
        {
            try
            {
                var body = $@"
                <html>
                <head>
                  <style>
                    body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background-color: #f8fafc; margin: 0; padding: 20px; }}
                    .card {{ max-width: 600px; margin: auto; background: #ffffff; border-radius: 8px; border: 1px solid #e2e8f0; overflow: hidden; }}
                    .header {{ background: #dc2626; color: #ffffff; padding: 24px; text-align: center; }}
                    .content {{ padding: 24px; color: #334155; font-size: 14px; line-height: 1.6; }}
                    .cancel-box {{ background: #fef2f2; border: 1px solid #fecaca; padding: 14px; border-radius: 6px; margin: 16px 0; }}
                    .footer {{ background: #f8fafc; padding: 16px; text-align: center; font-size: 12px; color: #94a3b8; border-top: 1px solid #e2e8f0; }}
                  </style>
                </head>
                <body>
                  <div class='card'>
                    <div class='header'>
                      <h1 style='margin: 0; font-size: 20px;'>Order Cancellation Notice</h1>
                      <p style='margin: 4px 0 0; color: #fecaca;'>Order #{orderId}</p>
                    </div>
                    <div class='content'>
                      <p>Hi <strong>{WebUtility.HtmlEncode(customerName)}</strong>,</p>
                      <p>Your order <strong>#{orderId}</strong> has been cancelled.</p>

                      <div class='cancel-box'>
                        <p style='margin: 0 0 4px;'><strong>Reason:</strong> {WebUtility.HtmlEncode(reason ?? "Requested by customer or store operations.")}</p>
                        <p style='margin: 0;'><strong>Refund Amount:</strong> ₹{refundAmount:F2} (will be credited back to your original payment method).</p>
                      </div>

                      <p>If you have any questions or did not authorize this change, please contact our support team immediately.</p>
                    </div>
                    <div class='footer'>
                      <p>© {DateTime.UtcNow.Year} Style Thread. All rights reserved.</p>
                    </div>
                  </div>
                </body>
                </html>";

                await SendEmailAsync(toEmail, $"Order #{orderId} Cancelled - Style Thread", body);
            }
            catch (Exception)
            {
                // Non-blocking
            }
        }

        public async Task SendLowStockAlertEmail(string toEmail, string storeName, List<LowStockAlertItemDto> lowStockItems)
        {
            try
            {
                var rowsHtml = new StringBuilder();
                foreach (var item in lowStockItems)
                {
                    var variantDesc = string.Join(" / ", new[] { item.ColorName, item.SizeName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    var stockBadge = item.CurrentInventory == 0
                        ? "<span style='color: #dc2626; font-weight: bold; background: #fee2e2; padding: 2px 6px; border-radius: 4px;'>OUT OF STOCK (0)</span>"
                        : $"<span style='color: #b45309; font-weight: bold; background: #fef3c7; padding: 2px 6px; border-radius: 4px;'>CRITICAL: {item.CurrentInventory} left</span>";

                    rowsHtml.Append($@"
                    <tr>
                      <td style='padding: 10px; border-bottom: 1px solid #e5e7eb;'>
                        <strong>{WebUtility.HtmlEncode(item.ProductName)}</strong>
                        {(string.IsNullOrEmpty(variantDesc) ? "" : $"<br/><small style='color: #6b7280;'>{WebUtility.HtmlEncode(variantDesc)}</small>")}
                      </td>
                      <td style='padding: 10px; border-bottom: 1px solid #e5e7eb; text-align: center;'>{stockBadge}</td>
                      <td style='padding: 10px; border-bottom: 1px solid #e5e7eb; text-align: right;'>₹{item.Price:F2}</td>
                    </tr>");
                }

                var body = $@"
                <!DOCTYPE html>
                <html>
                <head>
                  <style>
                    body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background-color: #f8fafc; margin: 0; padding: 24px; color: #1e293b; }}
                    .container {{ max-width: 620px; margin: auto; background-color: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; }}
                    .header {{ background-color: #dc2626; color: #ffffff; padding: 24px; text-align: center; }}
                    .header h1 {{ margin: 0; font-size: 20px; }}
                    .body {{ padding: 24px; }}
                    .alert-summary {{ background-color: #fff1f2; border: 1px solid #fecdd3; border-radius: 8px; padding: 12px 16px; margin-bottom: 20px; }}
                    .table {{ width: 100%; border-collapse: collapse; font-size: 14px; }}
                    .table th {{ background-color: #f1f5f9; padding: 10px; text-align: left; font-size: 12px; text-transform: uppercase; color: #475569; }}
                    .cta-btn {{ display: inline-block; background-color: #111827; color: #ffffff !important; padding: 12px 24px; border-radius: 8px; text-decoration: none; font-weight: 600; margin-top: 20px; }}
                    .footer {{ background-color: #f8fafc; padding: 16px 24px; text-align: center; font-size: 12px; color: #94a3b8; border-top: 1px solid #f1f5f9; }}
                  </style>
                </head>
                <body>
                  <div class='container'>
                    <div class='header'>
                      <h1>⚠️ Low Inventory Alert — {WebUtility.HtmlEncode(storeName)}</h1>
                    </div>
                    <div class='body'>
                      <div class='alert-summary'>
                        <strong style='color: #9f1239;'>Action Required:</strong>
                        <p style='margin: 4px 0 0; font-size: 14px; color: #be123c;'>
                          We detected <strong>{lowStockItems.Count} product variant(s)</strong> that have reached or dropped below critical replenishment thresholds (&le; 5 units).
                        </p>
                      </div>

                      <table class='table'>
                        <thead>
                          <tr>
                            <th>Item Details</th>
                            <th style='text-align: center;'>Stock Level</th>
                            <th style='text-align: right;'>Unit Price</th>
                          </tr>
                        </thead>
                        <tbody>
                          {rowsHtml}
                        </tbody>
                      </table>

                      <div style='text-align: center; margin-top: 24px;'>
                        <p style='font-size: 13px; color: #64748b; margin-bottom: 12px;'>Please restock these SKUs promptly in the merchant inventory portal to prevent lost sales.</p>
                        <a href='http://localhost:5176/productList' class='cta-btn'>Restock Inventory Now &rarr;</a>
                      </div>
                    </div>
                    <div class='footer'>
                      <p>&copy; {DateTime.UtcNow.Year} Style Thread Multi-Tenant Operations Engine. Automated Digest.</p>
                    </div>
                  </div>
                </body>
                </html>";

                await SendEmailAsync(toEmail, $"[Action Required] {lowStockItems.Count} Low Stock SKUs in {storeName}", body);
            }
            catch (Exception)
            {
                // Non-blocking
            }
        }

        public async Task SendReturnRequestedEmail(string toEmail, string customerName, int orderId, int returnRequestId, string reason, decimal amount)
        {
            try
            {
                var body = $@"
                <!DOCTYPE html>
                <html>
                <head>
                  <style>
                    body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background-color: #f8fafc; margin: 0; padding: 24px; color: #1e293b; }}
                    .container {{ max-width: 600px; margin: auto; background-color: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; }}
                    .header {{ background-color: #0f172a; color: #ffffff; padding: 24px; text-align: center; }}
                    .header h1 {{ margin: 0; font-size: 20px; }}
                    .body {{ padding: 24px; font-size: 14px; line-height: 1.6; }}
                    .badge {{ display: inline-block; background-color: #fef3c7; color: #b45309; padding: 4px 10px; border-radius: 9999px; font-weight: 700; font-size: 12px; }}
                    .details-box {{ background-color: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 16px; margin: 16px 0; }}
                    .footer {{ background-color: #f8fafc; padding: 16px 24px; text-align: center; font-size: 12px; color: #94a3b8; border-top: 1px solid #f1f5f9; }}
                  </style>
                </head>
                <body>
                  <div class='container'>
                    <div class='header'>
                      <h1>📦 Return Request Received</h1>
                    </div>
                    <div class='body'>
                      <p>Hi <strong>{WebUtility.HtmlEncode(customerName)}</strong>,</p>
                      <p>We've received your return request for <strong>Order #{orderId}</strong>. Our store operations team is reviewing your request.</p>
                      
                      <div class='details-box'>
                        <p style='margin: 0 0 8px;'><strong>Return Request ID:</strong> #{returnRequestId}</p>
                        <p style='margin: 0 0 8px;'><strong>Order Number:</strong> #{orderId}</p>
                        <p style='margin: 0 0 8px;'><strong>Selected Reason:</strong> {WebUtility.HtmlEncode(reason)}</p>
                        <p style='margin: 0 0 8px;'><strong>Requested Refund Amount:</strong> ₹{amount:F2}</p>
                        <p style='margin: 0;'><strong>Current Status:</strong> <span class='badge'>Pending Review</span></p>
                      </div>

                      <p>You will receive an update once the merchant has reviewed your request. You can also track the progress in your profile orders tab.</p>
                    </div>
                    <div class='footer'>
                      <p>&copy; {DateTime.UtcNow.Year} Style Thread Marketplace. All rights reserved.</p>
                    </div>
                  </div>
                </body>
                </html>";

                await SendEmailAsync(toEmail, $"Return Request #{returnRequestId} Logged for Order #{orderId}", body);
            }
            catch (Exception)
            {
                // Non-blocking
            }
        }

        public async Task SendReturnStatusUpdatedEmail(string toEmail, string customerName, int orderId, int returnRequestId, string newStatus, string? note, decimal refundAmount)
        {
            try
            {
                var isApproved = newStatus.Equals("Approved", StringComparison.OrdinalIgnoreCase);
                var isRefunded = newStatus.Equals("Refunded", StringComparison.OrdinalIgnoreCase);
                var isRejected = newStatus.Equals("Rejected", StringComparison.OrdinalIgnoreCase);

                var headerColor = isRefunded ? "#059669" : (isApproved ? "#2563eb" : (isRejected ? "#dc2626" : "#475569"));
                var title = isRefunded ? "💳 Return Refund Processed!" : (isApproved ? "✅ Return Request Approved" : (isRejected ? "❌ Return Request Rejected" : $"Return Status: {newStatus}"));

                var body = $@"
                <!DOCTYPE html>
                <html>
                <head>
                  <style>
                    body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background-color: #f8fafc; margin: 0; padding: 24px; color: #1e293b; }}
                    .container {{ max-width: 600px; margin: auto; background-color: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; }}
                    .header {{ background-color: {headerColor}; color: #ffffff; padding: 24px; text-align: center; }}
                    .header h1 {{ margin: 0; font-size: 20px; }}
                    .body {{ padding: 24px; font-size: 14px; line-height: 1.6; }}
                    .details-box {{ background-color: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 16px; margin: 16px 0; }}
                    .footer {{ background-color: #f8fafc; padding: 16px 24px; text-align: center; font-size: 12px; color: #94a3b8; border-top: 1px solid #f1f5f9; }}
                  </style>
                </head>
                <body>
                  <div class='container'>
                    <div class='header'>
                      <h1>{title}</h1>
                    </div>
                    <div class='body'>
                      <p>Hi <strong>{WebUtility.HtmlEncode(customerName)}</strong>,</p>
                      <p>Your return request <strong>#{returnRequestId}</strong> for <strong>Order #{orderId}</strong> has been updated to: <strong>{WebUtility.HtmlEncode(newStatus)}</strong>.</p>
                      
                      <div class='details-box'>
                        <p style='margin: 0 0 8px;'><strong>Status:</strong> {WebUtility.HtmlEncode(newStatus)}</p>
                        <p style='margin: 0 0 8px;'><strong>Refund Amount:</strong> ₹{refundAmount:F2}</p>
                        {(string.IsNullOrWhiteSpace(note) ? "" : $"<p style='margin: 0;'><strong>Store / Admin Notes:</strong> {WebUtility.HtmlEncode(note)}</p>")}
                      </div>

                      {(isApproved ? "<p><strong>Next Steps:</strong> Please keep the garment in its original packaging with tags intact. Our delivery partner will pick up the item within 48-72 hours.</p>" : "")}
                      {(isRefunded ? "<p>The refund amount has been successfully processed back to your payment source and will reflect in your account within 3-5 business days.</p>" : "")}
                      {(isRejected ? "<p>If you believe this decision was made in error, you may escalate this case into a platform dispute from your customer profile.</p>" : "")}
                    </div>
                    <div class='footer'>
                      <p>&copy; {DateTime.UtcNow.Year} Style Thread Marketplace. All rights reserved.</p>
                    </div>
                  </div>
                </body>
                </html>";

                await SendEmailAsync(toEmail, $"{title} — Order #{orderId}", body);
            }
            catch (Exception)
            {
                // Non-blocking
            }
        }

        private async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            var smtpServer = _configuration["EmailSettings:SmtpServer"];
            var port = int.Parse(_configuration["EmailSettings:Port"] ?? "587");
            var username = _configuration["EmailSettings:Username"];
            var password = _configuration["EmailSettings:Password"];
            var fromEmail = _configuration["EmailSettings:From"];

            var mail = new MailMessage
            {
                From = new MailAddress(!string.IsNullOrEmpty(fromEmail) ? fromEmail : "noreply@dukaanonline.com", "DukaanOnline Platform"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };

            mail.To.Add(toEmail);

            using var smtp = new SmtpClient(smtpServer, port);
            smtp.Credentials = new NetworkCredential(username, password);
            smtp.EnableSsl = true;
            await smtp.SendMailAsync(mail);
        }

    }
}
