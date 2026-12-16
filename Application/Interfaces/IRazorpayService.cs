using Application.DTO.Payment;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IRazorpayService
    {
        Task<RazorpayPaymentLinkResponse> CreatePaymentLinkAsync(RazorpayPaymentLinkRequest paymentLinkRequest);
        Task<RazorpayOrderResponseDTO> CreateOrderAsync(RazorpayOrderRequestDTO request, CancellationToken cancellationToken = default);
        bool VerifyPaymentSignature(RazorpayPaymentVerificationRequestDTO request);
        bool VerifyWebhookSignature(string rawBody, string receivedSignature, string? secret = null);
        Task<RazorpayRefundResponseDTO> ProcessRefundAsync(string paymentId, decimal amount, string? note = null, CancellationToken cancellationToken = default);
    }
}
