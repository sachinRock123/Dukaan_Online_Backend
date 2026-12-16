using Application.DTO;
using Application.Features.Invoices.Commands;
using Application.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers.Webhooks
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class RazorpayWebhookController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly IRazorpayService _razorpayService;
        private readonly ILogger<RazorpayWebhookController> _logger;
        private readonly string _webhookSecret;

        public RazorpayWebhookController(
            ISender mediator,
            IRazorpayService razorpayService,
            IConfiguration configuration,
            ILogger<RazorpayWebhookController> logger)
        {
            _mediator = mediator;
            _razorpayService = razorpayService;
            _logger = logger;
            _webhookSecret = configuration["Razorpay:WebhookSecret"] ?? configuration["Razorpay:ApiSecret"] ?? string.Empty;
        }

        /// <summary>
        /// Webhook listener for incoming Razorpay payment events.
        /// Verifies HMAC SHA-256 signature and applies idempotent invoice status transitions.
        /// </summary>
        [HttpPost("razorpay")]
        [HttpPost("razorpay/subscription")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> HandleRazorpayWebhook(CancellationToken cancellationToken)
        {
            // 1. Read Raw Body
            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var rawBody = await reader.ReadToEndAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(rawBody))
            {
                _logger.LogWarning("Razorpay webhook received with empty payload.");
                return BadRequest(new { success = false, message = "Empty webhook payload." });
            }

            // 2. Validate Signature Header
            if (!Request.Headers.TryGetValue("X-Razorpay-Signature", out var signatureHeader) ||
                string.IsNullOrWhiteSpace(signatureHeader))
            {
                _logger.LogWarning("Razorpay webhook missing X-Razorpay-Signature header.");
                return BadRequest(new { success = false, message = "Missing X-Razorpay-Signature header." });
            }

            string signature = signatureHeader.ToString();
            bool isValid = _razorpayService.VerifyWebhookSignature(rawBody, signature, _webhookSecret);

            if (!isValid)
            {
                _logger.LogWarning("Razorpay webhook HMAC signature verification failed. Signature: {Signature}", signature);
                return BadRequest(new { success = false, message = "Invalid Razorpay webhook signature." });
            }

            // 3. Parse Event and Payload
            try
            {
                using var jsonDoc = JsonDocument.Parse(rawBody);
                var root = jsonDoc.RootElement;

                var eventName = root.TryGetProperty("event", out var evProp) ? evProp.GetString() : string.Empty;
                _logger.LogInformation("Processing Razorpay webhook event: {Event}", eventName);

                if (string.Equals(eventName, "payment.captured", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(eventName, "order.paid", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(eventName, "invoice.paid", StringComparison.OrdinalIgnoreCase))
                {
                    int? targetInvoiceId = null;
                    string paymentId = string.Empty;
                    string orderId = string.Empty;

                    // Inspect payload for notes/invoiceId
                    if (root.TryGetProperty("payload", out var payloadProp))
                    {
                        if (payloadProp.TryGetProperty("payment", out var paymentProp) &&
                            paymentProp.TryGetProperty("entity", out var paymentEntity))
                        {
                            paymentId = paymentEntity.TryGetProperty("id", out var pId) ? pId.GetString() ?? string.Empty : string.Empty;
                            orderId = paymentEntity.TryGetProperty("order_id", out var oId) ? oId.GetString() ?? string.Empty : string.Empty;

                            if (paymentEntity.TryGetProperty("notes", out var notesProp))
                            {
                                if (notesProp.TryGetProperty("invoiceId", out var invNote) && int.TryParse(invNote.GetString(), out var parsedId))
                                {
                                    targetInvoiceId = parsedId;
                                }
                            }
                        }

                        if (!targetInvoiceId.HasValue && payloadProp.TryGetProperty("order", out var orderProp) &&
                            orderProp.TryGetProperty("entity", out var orderEntity))
                        {
                            if (string.IsNullOrEmpty(orderId) && orderEntity.TryGetProperty("id", out var ordId))
                            {
                                orderId = ordId.GetString() ?? string.Empty;
                            }

                            if (orderEntity.TryGetProperty("notes", out var orderNotes))
                            {
                                if (orderNotes.TryGetProperty("invoiceId", out var invNote) && int.TryParse(invNote.GetString(), out var parsedId))
                                {
                                    targetInvoiceId = parsedId;
                                }
                            }
                        }
                    }

                    if (targetInvoiceId.HasValue || !string.IsNullOrWhiteSpace(orderId))
                    {
                        var processResult = await _mediator.Send(new ProcessInvoicePaymentCommand(
                            invoiceId: targetInvoiceId,
                            razorpayPaymentId: paymentId,
                            razorpayOrderId: orderId,
                            currentUserId: 1), cancellationToken);

                        _logger.LogInformation("Webhook processed invoice: Success={Success}, Msg={Message}",
                            processResult.Success, processResult.Message);

                        return Ok(new
                        {
                            status = "processed",
                            event_name = eventName,
                            invoice_id = processResult.Content?.InvoiceId ?? targetInvoiceId,
                            message = processResult.Message
                        });
                    }
                }

                return Ok(new
                {
                    status = "ignored",
                    event_name = eventName,
                    message = "Event acknowledged without invoice action."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse and process Razorpay webhook payload.");
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, message = ex.Message });
            }
        }
    }
}
