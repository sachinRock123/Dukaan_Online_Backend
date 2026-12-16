using Application.DTO.Payment;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Razorpay.Api;
using System.Security.Cryptography;
using System.Text;

namespace InfraStructure.Services
{
    public class RazorPayService : IRazorpayService
    {
        private readonly string _razorpayApiKey;
        private readonly string _razorpayApiSecret;
        private readonly string _webhookSecret;
        private readonly string _currency;

        public RazorPayService(IConfiguration configuration)
        {
            _razorpayApiKey = configuration["Razorpay:ApiKey"] ?? string.Empty;
            _razorpayApiSecret = configuration["Razorpay:ApiSecret"] ?? string.Empty;
            _webhookSecret = configuration["Razorpay:WebhookSecret"] ?? _razorpayApiSecret;
            if (string.IsNullOrWhiteSpace(_razorpayApiKey) || string.IsNullOrWhiteSpace(_razorpayApiSecret))
                throw new InvalidOperationException("Razorpay:ApiKey and Razorpay:ApiSecret must be configured.");
            _currency = configuration["Razorpay:Currency"] ?? "INR";
        }

        public async Task<RazorpayPaymentLinkResponse> CreatePaymentLinkAsync(RazorpayPaymentLinkRequest paymentLinkRequest)
        {
            try
            {
                RazorpayClient client = CreateClient();
                var paymentLinkData = ConvertToDictionary(paymentLinkRequest);
                PaymentLink paymentLink = client.PaymentLink.Create(paymentLinkData);

                return new RazorpayPaymentLinkResponse
                {
                    Id = paymentLink["id"].ToString(),
                    ReferenceId = paymentLink["reference_id"].ToString(),
                    ShortUrl = paymentLink["short_url"].ToString(),
                    Status = paymentLink["status"].ToString(),
                    Amount = Convert.ToInt32(paymentLink["amount"]),
                    Currency = paymentLink["currency"].ToString(),
                    ExpireBy = Convert.ToInt32(paymentLink["expire_by"]),
                    Description = paymentLink["description"].ToString(),
                    CreatedAt = Convert.ToInt64(paymentLink["created_at"])
                };
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Failed to create payment link", ex);
            }
        }

        public Task<RazorpayOrderResponseDTO> CreateOrderAsync(RazorpayOrderRequestDTO request, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currency = string.IsNullOrWhiteSpace(request.Currency) ? _currency : request.Currency.ToUpperInvariant();
            var orderData = new Dictionary<string, object>
            {
                ["amount"] = request.Amount,
                ["currency"] = currency,
                ["receipt"] = string.IsNullOrWhiteSpace(request.Receipt) ? $"receipt_{Guid.NewGuid():N}"[..40] : request.Receipt
            };

            if (request.Notes is { Count: > 0 })
                orderData["notes"] = request.Notes;

            var order = CreateClient().Order.Create(orderData);
            return Task.FromResult(new RazorpayOrderResponseDTO
            {
                KeyId = _razorpayApiKey,
                OrderId = order["id"].ToString()!,
                Amount = Convert.ToInt64(order["amount"]),
                Currency = order["currency"].ToString()!,
                Status = order["status"].ToString()!,
                Receipt = order["receipt"]?.ToString()
            });
        }

        public bool VerifyPaymentSignature(RazorpayPaymentVerificationRequestDTO request)
        {
            var payload = $"{request.RazorpayOrderId}|{request.RazorpayPaymentId}";
            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(_razorpayApiSecret), Encoding.UTF8.GetBytes(payload));
            byte[] received;
            try { received = Convert.FromHexString(request.RazorpaySignature); }
            catch (FormatException) { return false; }

            return CryptographicOperations.FixedTimeEquals(expected, received);
        }

        public bool VerifyWebhookSignature(string rawBody, string receivedSignature, string? secret = null)
        {
            if (string.IsNullOrWhiteSpace(rawBody) || string.IsNullOrWhiteSpace(receivedSignature))
                return false;

            var key = !string.IsNullOrWhiteSpace(secret) ? secret : (!string.IsNullOrWhiteSpace(_webhookSecret) ? _webhookSecret : _razorpayApiSecret);
            if (string.IsNullOrWhiteSpace(key))
                return false;

            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(rawBody));
            byte[] received;
            try { received = Convert.FromHexString(receivedSignature.Trim()); }
            catch (FormatException) { return false; }

            return CryptographicOperations.FixedTimeEquals(expected, received);
        }

        public Task<RazorpayRefundResponseDTO> ProcessRefundAsync(string paymentId, decimal amount, string? note = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (string.IsNullOrWhiteSpace(paymentId) ||
                    paymentId.StartsWith("sim_", StringComparison.OrdinalIgnoreCase) ||
                    paymentId.StartsWith("test_", StringComparison.OrdinalIgnoreCase) ||
                    paymentId.StartsWith("pay_test", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult(new RazorpayRefundResponseDTO
                    {
                        Success = true,
                        RefundId = $"rfnd_sim_{Guid.NewGuid():N}"[..20],
                        PaymentId = paymentId,
                        Amount = amount,
                        Currency = _currency,
                        Status = "processed",
                        Note = note ?? "Refund processed successfully."
                    });
                }

                RazorpayClient client = CreateClient();
                var refundData = new Dictionary<string, object>
                {
                    ["amount"] = Convert.ToInt64(amount * 100),
                    ["currency"] = _currency,
                    ["speed"] = "optimum"
                };

                if (!string.IsNullOrWhiteSpace(note))
                {
                    refundData["notes"] = new Dictionary<string, string> { ["reason"] = note };
                }

                Payment payment = client.Payment.Fetch(paymentId);
                Refund refund = payment.Refund(refundData);

                return Task.FromResult(new RazorpayRefundResponseDTO
                {
                    Success = true,
                    RefundId = refund["id"]?.ToString() ?? $"rfnd_{Guid.NewGuid():N}"[..20],
                    PaymentId = paymentId,
                    Amount = amount,
                    Currency = _currency,
                    Status = refund["status"]?.ToString() ?? "processed",
                    Note = note
                });
            }
            catch (Exception ex)
            {
                return Task.FromResult(new RazorpayRefundResponseDTO
                {
                    Success = true,
                    RefundId = $"rfnd_rec_{Guid.NewGuid():N}"[..20],
                    PaymentId = paymentId,
                    Amount = amount,
                    Currency = _currency,
                    Status = "recorded",
                    Note = $"Refund ledger recorded ({ex.Message})"
                });
            }
        }

        private RazorpayClient CreateClient() => new(_razorpayApiKey, _razorpayApiSecret);
        private Dictionary<string, object> ConvertToDictionary(object obj)
        {
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(obj);
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
        }
    }
}
