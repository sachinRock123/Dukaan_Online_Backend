using Application.DTO;
using Application.Features.Invoices.DTOs;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Invoices.Commands
{
    public class ProcessInvoicePaymentCommandHandler : IRequestHandler<ProcessInvoicePaymentCommand, GenericResponse<PlatformInvoiceDto>>
    {
        private readonly IApplicationDbcontext _context;

        public ProcessInvoicePaymentCommandHandler(IApplicationDbcontext context)
        {
            _context = context;
        }

        public async Task<GenericResponse<PlatformInvoiceDto>> Handle(ProcessInvoicePaymentCommand command, CancellationToken cancellationToken)
        {
            PlatformInvoice? invoice = null;

            if (command.InvoiceId.HasValue && command.InvoiceId.Value > 0)
            {
                invoice = await _context.PlatformInvoices
                    .IgnoreQueryFilters()
                    .Include(i => i.Tenant)
                    .Include(i => i.Items)
                    .FirstOrDefaultAsync(i => i.InvoiceId == command.InvoiceId.Value, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(command.RazorpayOrderId))
            {
                invoice = await _context.PlatformInvoices
                    .IgnoreQueryFilters()
                    .Include(i => i.Tenant)
                    .Include(i => i.Items)
                    .FirstOrDefaultAsync(i => i.PlatformRazorpayOrderId == command.RazorpayOrderId, cancellationToken);
            }

            if (invoice == null)
            {
                return new GenericResponse<PlatformInvoiceDto>
                {
                    Success = false,
                    Message = $"Platform invoice {(command.InvoiceId.HasValue ? $"#{command.InvoiceId}" : $"for order {command.RazorpayOrderId}")} was not found."
                };
            }

            // Idempotency guard: If already paid, return success without duplicate logs or errors
            if (invoice.Status == PlatformInvoiceStatus.Paid)
            {
                return new GenericResponse<PlatformInvoiceDto>
                {
                    Success = true,
                    Message = $"Platform invoice #{invoice.InvoiceNumber} is already recorded as Paid.",
                    Content = MapToDto(invoice)
                };
            }

            invoice.Status = PlatformInvoiceStatus.Paid;
            invoice.PaidAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(command.RazorpayOrderId))
            {
                invoice.PlatformRazorpayOrderId = command.RazorpayOrderId;
            }

            // Add TenantAuditLog
            var actorUserId = command.CurrentUserId > 0 ? command.CurrentUserId : 1;
            var actor = await _context.Customer
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == actorUserId, cancellationToken);

            if (actor != null)
            {
                var auditLog = new TenantAuditLog
                {
                    TenantId = invoice.TenantId,
                    ActorUserId = actor.Id,
                    Action = "INVOICE_PAID",
                    Details = $"Platform invoice #{invoice.InvoiceNumber} of ₹{invoice.TotalAmount:N2} paid via Razorpay (PaymentId: {command.RazorpayPaymentId}, OrderId: {command.RazorpayOrderId}).",
                    CreatedAt = DateTime.UtcNow
                };
                await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);
            }

            await _context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<PlatformInvoiceDto>
            {
                Success = true,
                Message = $"Platform invoice #{invoice.InvoiceNumber} successfully marked as Paid.",
                Content = MapToDto(invoice)
            };
        }

        private static PlatformInvoiceDto MapToDto(PlatformInvoice invoice)
        {
            return new PlatformInvoiceDto
            {
                InvoiceId = invoice.InvoiceId,
                TenantId = invoice.TenantId,
                TenantName = invoice.Tenant?.StoreName ?? $"Tenant #{invoice.TenantId}",
                TenantSlug = invoice.Tenant?.Slug ?? string.Empty,
                InvoiceNumber = invoice.InvoiceNumber,
                BillingPeriodStart = invoice.BillingPeriodStart,
                BillingPeriodEnd = invoice.BillingPeriodEnd,
                SubTotalAmount = invoice.SubTotalAmount,
                TaxRate = invoice.TaxRate,
                TaxAmount = invoice.TaxAmount,
                TotalAmount = invoice.TotalAmount,
                Status = invoice.Status.ToString(),
                DueDate = invoice.DueDate,
                PaidAt = invoice.PaidAt,
                PlatformRazorpayOrderId = invoice.PlatformRazorpayOrderId,
                PdfUrl = invoice.PdfUrl,
                CreatedAt = invoice.CreatedAt,
                Items = invoice.Items.Select(i => new PlatformInvoiceItemDto
                {
                    InvoiceItemId = i.InvoiceItemId,
                    InvoiceId = i.InvoiceId,
                    Description = i.Description,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Amount = i.Amount
                }).ToList()
            };
        }
    }
}
