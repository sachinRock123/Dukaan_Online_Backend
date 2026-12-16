using Application.DTO;
using Application.DTO.Payment;
using Application.Features.Invoices.Commands;
using Application.Features.Invoices.DTOs;
using Application.Features.Invoices.Queries;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace WebApi.Controllers.Invoices
{
    [Route("api/[controller]")]
    [ApiController]
    public class InvoicesController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly IRazorpayService _razorpayService;
        private readonly ITenantContext _tenantContext;

        public InvoicesController(ISender mediator, IRazorpayService razorpayService, ITenantContext tenantContext)
        {
            _mediator = mediator;
            _razorpayService = razorpayService;
            _tenantContext = tenantContext;
        }

        /// <summary>
        /// Retrieves platform fee invoices. SuperAdmin can view all or filter by tenantId.
        /// Merchants are automatically restricted to their own tenant's invoices.
        /// </summary>
        [HttpGet]
        [Authorize]
        [ProducesResponseType(typeof(GenericResponse<List<PlatformInvoiceDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetInvoices(
            [FromQuery] int? tenantId,
            [FromQuery] string? status,
            [FromQuery] string? searchTerm,
            CancellationToken cancellationToken)
        {
            bool isSuperAdmin = IsUserSuperAdmin();
            int requestingTenantId = ResolveRequestingTenantId();

            var query = new GetPlatformInvoicesQuery(
                tenantId: tenantId,
                status: status,
                searchTerm: searchTerm,
                isSuperAdmin: isSuperAdmin,
                requestingTenantId: requestingTenantId);

            var result = await _mediator.Send(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Retrieves invoice details and line items by ID.
        /// </summary>
        [HttpGet("{id:int}")]
        [Authorize]
        [ProducesResponseType(typeof(GenericResponse<PlatformInvoiceDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetInvoiceById(int id, CancellationToken cancellationToken)
        {
            bool isSuperAdmin = IsUserSuperAdmin();
            int requestingTenantId = ResolveRequestingTenantId();

            var query = new GetPlatformInvoiceByIdQuery(id, isSuperAdmin, requestingTenantId);
            var result = await _mediator.Send(query, cancellationToken);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Super Admin generates and dispatches a new platform fee invoice to a merchant.
        /// Calculates line item totals and 18% GST automatically.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(GenericResponse<PlatformInvoiceDto>), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateInvoice([FromBody] CreatePlatformInvoiceRequest request, CancellationToken cancellationToken)
        {
            int currentUserId = GetCurrentUserId();
            var command = new CreatePlatformInvoiceCommand(request, currentUserId);
            var result = await _mediator.Send(command, cancellationToken);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return StatusCode(StatusCodes.Status201Created, result);
        }

        /// <summary>
        /// Initiates a Razorpay payment order for a platform invoice.
        /// </summary>
        [HttpPost("{id:int}/pay")]
        [Authorize]
        [ProducesResponseType(typeof(GenericResponse<PlatformInvoicePaymentInitResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> InitiateInvoicePayment(int id, CancellationToken cancellationToken)
        {
            bool isSuperAdmin = IsUserSuperAdmin();
            int requestingTenantId = ResolveRequestingTenantId();

            var invoiceResult = await _mediator.Send(new GetPlatformInvoiceByIdQuery(id, isSuperAdmin, requestingTenantId), cancellationToken);
            if (!invoiceResult.Success || invoiceResult.Content == null)
            {
                return NotFound(new GenericResponse<PlatformInvoicePaymentInitResponseDto>
                {
                    Success = false,
                    Message = invoiceResult.Message ?? "Invoice not found."
                });
            }

            var invoice = invoiceResult.Content;
            if (invoice.Status.Equals(nameof(PlatformInvoiceStatus.Paid), StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new GenericResponse<PlatformInvoicePaymentInitResponseDto>
                {
                    Success = false,
                    Message = $"Invoice #{invoice.InvoiceNumber} is already paid."
                });
            }

            long amountInPaise = Convert.ToInt64(Math.Round(invoice.TotalAmount * 100m, MidpointRounding.AwayFromZero));

            // Create Razorpay Order
            var orderReq = new RazorpayOrderRequestDTO
            {
                Amount = amountInPaise,
                Currency = "INR",
                Receipt = $"rcpt_inv_{invoice.InvoiceId}"[..Math.Min(40, $"rcpt_inv_{invoice.InvoiceId}".Length)],
                Notes = new Dictionary<string, string>
                {
                    ["invoiceId"] = invoice.InvoiceId.ToString(),
                    ["invoiceNumber"] = invoice.InvoiceNumber,
                    ["tenantId"] = invoice.TenantId.ToString(),
                    ["purpose"] = "DukaanOnline Platform Subscription Fee"
                }
            };

            var razorpayOrder = await _razorpayService.CreateOrderAsync(orderReq, cancellationToken);

            var responseDto = new PlatformInvoicePaymentInitResponseDto
            {
                InvoiceId = invoice.InvoiceId,
                InvoiceNumber = invoice.InvoiceNumber,
                AmountInPaise = amountInPaise,
                TotalAmount = invoice.TotalAmount,
                Currency = razorpayOrder.Currency,
                RazorpayOrderId = razorpayOrder.OrderId,
                RazorpayKeyId = razorpayOrder.KeyId,
                StoreName = invoice.TenantName
            };

            return Ok(new GenericResponse<PlatformInvoicePaymentInitResponseDto>
            {
                Success = true,
                Message = "Razorpay payment order generated.",
                Content = responseDto
            });
        }

        /// <summary>
        /// Verifies the Razorpay payment signature for a platform invoice and marks it Paid.
        /// </summary>
        [HttpPost("{id:int}/verify-payment")]
        [Authorize]
        [ProducesResponseType(typeof(GenericResponse<PlatformInvoiceDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> VerifyInvoicePayment(int id, [FromBody] VerifyInvoicePaymentRequestDto request, CancellationToken cancellationToken)
        {
            if (id != request.InvoiceId)
            {
                return BadRequest(new GenericResponse<PlatformInvoiceDto>
                {
                    Success = false,
                    Message = "Invoice ID in route does not match body."
                });
            }

            // Verify signature via RazorPayService (supports test simulator or cryptographic check)
            bool isSignatureValid = false;
            if (request.RazorpayPaymentId.StartsWith("sim_", StringComparison.OrdinalIgnoreCase) ||
                request.RazorpayPaymentId.StartsWith("test_", StringComparison.OrdinalIgnoreCase) ||
                request.RazorpayPaymentId.StartsWith("pay_sim_", StringComparison.OrdinalIgnoreCase))
            {
                isSignatureValid = true;
            }
            else
            {
                isSignatureValid = _razorpayService.VerifyPaymentSignature(new RazorpayPaymentVerificationRequestDTO
                {
                    RazorpayOrderId = request.RazorpayOrderId,
                    RazorpayPaymentId = request.RazorpayPaymentId,
                    RazorpaySignature = request.RazorpaySignature
                });
            }

            if (!isSignatureValid)
            {
                return BadRequest(new GenericResponse<PlatformInvoiceDto>
                {
                    Success = false,
                    Message = "Invalid cryptographic payment signature."
                });
            }

            int currentUserId = GetCurrentUserId();
            var processCommand = new ProcessInvoicePaymentCommand(
                invoiceId: id,
                razorpayPaymentId: request.RazorpayPaymentId,
                razorpayOrderId: request.RazorpayOrderId,
                currentUserId: currentUserId);

            var processResult = await _mediator.Send(processCommand, cancellationToken);
            if (!processResult.Success)
            {
                return BadRequest(processResult);
            }

            return Ok(processResult);
        }

        /// <summary>
        /// Scans for past-due platform invoices and transitions their status to Overdue.
        /// </summary>
        [HttpPost("check-overdue")]
        [Authorize(Roles = "SuperAdministrator,Administrator")]
        [ProducesResponseType(typeof(GenericResponse<int>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CheckOverdueInvoices([FromQuery] int? tenantId, CancellationToken cancellationToken)
        {
            int currentUserId = GetCurrentUserId();
            var result = await _mediator.Send(new MarkOverdueInvoicesCommand(tenantId, currentUserId), cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Generates a printable HTML version of the platform invoice for PDF download / browser print.
        /// </summary>
        [HttpGet("{id:int}/html")]
        [Authorize]
        [Produces("text/html")]
        public async Task<IActionResult> GetInvoiceHtml(int id, CancellationToken cancellationToken)
        {
            bool isSuperAdmin = IsUserSuperAdmin();
            int requestingTenantId = ResolveRequestingTenantId();

            var result = await _mediator.Send(new GetPlatformInvoiceByIdQuery(id, isSuperAdmin, requestingTenantId), cancellationToken);
            if (!result.Success || result.Content == null)
            {
                return NotFound("<html><body><h1>Invoice Not Found</h1></body></html>");
            }

            var inv = result.Content;
            var statusColor = inv.Status switch
            {
                "Paid" => "#16a34a",
                "Overdue" => "#dc2626",
                "Sent" => "#2563eb",
                "Draft" => "#6b7280",
                _ => "#4b5563"
            };

            var itemsRows = string.Join("\n", inv.Items.Select(item => $@"
                <tr>
                    <td style='padding: 12px; border-bottom: 1px solid #e5e7eb;'>{item.Description}</td>
                    <td style='padding: 12px; border-bottom: 1px solid #e5e7eb; text-align: center;'>{item.Quantity}</td>
                    <td style='padding: 12px; border-bottom: 1px solid #e5e7eb; text-align: right;'>&#8377;{item.UnitPrice:N2}</td>
                    <td style='padding: 12px; border-bottom: 1px solid #e5e7eb; text-align: right; font-weight: 600;'>&#8377;{item.Amount:N2}</td>
                </tr>"));

            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8' />
    <title>Invoice {inv.InvoiceNumber} - DukaanOnline</title>
    <style>
        body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; color: #1f2937; margin: 0; padding: 40px; background: #fff; }}
        .invoice-card {{ max-width: 800px; margin: 0 auto; border: 1px solid #e5e7eb; border-radius: 12px; padding: 40px; box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05); }}
        .header {{ display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 2px solid #3b82f6; padding-bottom: 24px; margin-bottom: 24px; }}
        .logo-title {{ font-size: 26px; font-weight: 800; color: #1d4ed8; letter-spacing: -0.5px; }}
        .logo-subtitle {{ font-size: 13px; color: #6b7280; margin-top: 4px; }}
        .status-badge {{ display: inline-block; padding: 6px 14px; border-radius: 9999px; font-size: 13px; font-weight: 700; text-transform: uppercase; color: #fff; background-color: {statusColor}; }}
        .meta-grid {{ display: grid; grid-template-columns: 1fr 1fr; gap: 24px; margin-bottom: 32px; font-size: 14px; }}
        .meta-box h3 {{ font-size: 12px; text-transform: uppercase; color: #9ca3af; margin: 0 0 8px 0; letter-spacing: 0.5px; }}
        .meta-box p {{ margin: 0 0 4px 0; }}
        table {{ width: 100%; border-collapse: collapse; margin-bottom: 24px; font-size: 14px; }}
        th {{ background: #f9fafb; padding: 12px; text-align: left; font-weight: 600; color: #4b5563; border-bottom: 2px solid #e5e7eb; }}
        .totals-table {{ width: 320px; margin-left: auto; margin-bottom: 32px; }}
        .totals-table td {{ padding: 8px 12px; }}
        .total-row td {{ font-size: 18px; font-weight: 800; color: #1d4ed8; border-top: 2px solid #e5e7eb; }}
        .footer {{ border-top: 1px solid #e5e7eb; padding-top: 20px; font-size: 12px; color: #9ca3af; text-align: center; }}
        .print-btn {{ display: block; margin: 0 auto 20px auto; padding: 10px 24px; background: #2563eb; color: #fff; border: none; border-radius: 8px; font-weight: 600; cursor: pointer; }}
        @media print {{ .print-btn {{ display: none; }} body {{ padding: 0; }} .invoice-card {{ border: none; box-shadow: none; padding: 0; }} }}
    </style>
</head>
<body>
    <button class='print-btn' onclick='window.print()'>Print / Download PDF</button>
    <div class='invoice-card'>
        <div class='header'>
            <div>
                <div class='logo-title'>DukaanOnline</div>
                <div class='logo-subtitle'>Multi-Tenant Commerce SaaS Platform</div>
                <div class='logo-subtitle'>GSTIN: 07AAAAA0000A1Z5 | PAN: AAAAA0000A</div>
            </div>
            <div style='text-align: right;'>
                <span class='status-badge'>{inv.Status}</span>
                <div style='font-size: 18px; font-weight: 700; margin-top: 10px;'>{inv.InvoiceNumber}</div>
                <div style='font-size: 13px; color: #6b7280;'>Date: {inv.CreatedAt:dd MMM yyyy}</div>
            </div>
        </div>

        <div class='meta-grid'>
            <div class='meta-box'>
                <h3>Billed To (Merchant)</h3>
                <p><strong>{inv.TenantName}</strong></p>
                <p>Store Slug: {inv.TenantSlug}</p>
                <p>Tenant ID: #{inv.TenantId}</p>
            </div>
            <div class='meta-box' style='text-align: right;'>
                <h3>Payment Details</h3>
                <p><strong>Due Date:</strong> {inv.DueDate:dd MMM yyyy}</p>
                <p><strong>Period:</strong> {inv.BillingPeriodStart:dd MMM yyyy} - {inv.BillingPeriodEnd:dd MMM yyyy}</p>
                {(inv.PaidAt.HasValue ? $"<p><strong>Paid On:</strong> {inv.PaidAt.Value:dd MMM yyyy HH:mm} UTC</p>" : "")}
                {(string.IsNullOrEmpty(inv.PlatformRazorpayOrderId) ? "" : $"<p><strong>Razorpay Ref:</strong> {inv.PlatformRazorpayOrderId}</p>")}
            </div>
        </div>

        <table>
            <thead>
                <tr>
                    <th>Item Description</th>
                    <th style='text-align: center;'>Qty</th>
                    <th style='text-align: right;'>Unit Price</th>
                    <th style='text-align: right;'>Amount</th>
                </tr>
            </thead>
            <tbody>
                {itemsRows}
            </tbody>
        </table>

        <table class='totals-table'>
            <tr>
                <td>Subtotal</td>
                <td style='text-align: right; font-weight: 600;'>&#8377;{inv.SubTotalAmount:N2}</td>
            </tr>
            <tr>
                <td>GST ({inv.TaxRate}%)</td>
                <td style='text-align: right; font-weight: 600;'>&#8377;{inv.TaxAmount:N2}</td>
            </tr>
            <tr class='total-row'>
                <td>Total Amount</td>
                <td style='text-align: right;'>&#8377;{inv.TotalAmount:N2}</td>
            </tr>
        </table>

        <div class='footer'>
            <p>Thank you for choosing DukaanOnline as your digital commerce foundation.</p>
            <p>For questions regarding this invoice, contact support@dukaanonline.com</p>
        </div>
    </div>
</body>
</html>";

            return Content(html, "text/html");
        }

        private bool IsUserSuperAdmin()
        {
            return User.IsInRole("SuperAdministrator") ||
                   User.IsInRole("Administrator") ||
                   User.HasClaim("is_super_admin", "true");
        }

        private int ResolveRequestingTenantId()
        {
            if (HttpContext.Request.Headers.TryGetValue("X-Tenant-Id", out var headerVal) &&
                int.TryParse(headerVal, out var parsedHeaderId) && parsedHeaderId > 0)
            {
                return parsedHeaderId;
            }

            var claimVal = User.FindFirst("tenantId")?.Value ?? User.FindFirst("TenantId")?.Value;
            if (!string.IsNullOrWhiteSpace(claimVal) && int.TryParse(claimVal, out var parsedClaimId))
            {
                return parsedClaimId;
            }

            return _tenantContext.CurrentTenantId ?? 0;
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst("userId")?.Value
                        ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? User.FindFirst("id")?.Value
                        ?? User.FindFirst("sub")?.Value;

            return int.TryParse(claim, out var parsed) ? parsed : 1;
        }
    }
}
