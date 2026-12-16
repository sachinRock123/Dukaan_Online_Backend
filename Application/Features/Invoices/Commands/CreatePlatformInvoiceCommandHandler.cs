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
    public class CreatePlatformInvoiceCommandHandler : IRequestHandler<CreatePlatformInvoiceCommand, GenericResponse<PlatformInvoiceDto>>
    {
        private readonly IApplicationDbcontext _context;

        public CreatePlatformInvoiceCommandHandler(IApplicationDbcontext context)
        {
            _context = context;
        }

        public async Task<GenericResponse<PlatformInvoiceDto>> Handle(CreatePlatformInvoiceCommand command, CancellationToken cancellationToken)
        {
            var req = command.Request;

            if (req.TenantId <= 0)
            {
                return new GenericResponse<PlatformInvoiceDto>
                {
                    Success = false,
                    Message = "Target TenantId is required to generate a platform invoice."
                };
            }

            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == req.TenantId, cancellationToken);

            if (tenant == null)
            {
                return new GenericResponse<PlatformInvoiceDto>
                {
                    Success = false,
                    Message = $"Tenant #{req.TenantId} does not exist."
                };
            }

            if (req.Items == null || !req.Items.Any())
            {
                return new GenericResponse<PlatformInvoiceDto>
                {
                    Success = false,
                    Message = "At least one line item is required to generate an invoice."
                };
            }

            // Calculate Subtotal & Line items
            decimal subTotal = 0;
            var invoiceItems = new System.Collections.Generic.List<PlatformInvoiceItem>();

            foreach (var item in req.Items)
            {
                var qty = item.Quantity > 0 ? item.Quantity : 1;
                var unitPrice = item.UnitPrice > 0 ? item.UnitPrice : 0;
                var amount = Math.Round(qty * unitPrice, 2);
                subTotal += amount;

                invoiceItems.Add(new PlatformInvoiceItem
                {
                    Description = string.IsNullOrWhiteSpace(item.Description) ? "Platform Subscription / Usage Fee" : item.Description.Trim(),
                    Quantity = qty,
                    UnitPrice = unitPrice,
                    Amount = amount
                });
            }

            // Calculate 18% GST
            const decimal taxRate = 18.00m;
            decimal taxAmount = Math.Round(subTotal * (taxRate / 100m), 2);
            decimal totalAmount = subTotal + taxAmount;

            // Generate Invoice Number if not given
            string invoiceNumber = req.InvoiceNumber?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(invoiceNumber))
            {
                var count = await _context.PlatformInvoices
                    .IgnoreQueryFilters()
                    .CountAsync(cancellationToken);
                invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMM}-{tenant.Slug.ToUpperInvariant()}-{(count + 1):D3}";
            }

            var dueDate = req.DueDate > DateTime.MinValue ? req.DueDate : DateTime.UtcNow.AddDays(15);

            var invoice = new PlatformInvoice
            {
                TenantId = req.TenantId,
                InvoiceNumber = invoiceNumber,
                BillingPeriodStart = req.BillingPeriodStart ?? DateTime.UtcNow.AddMonths(-1),
                BillingPeriodEnd = req.BillingPeriodEnd ?? DateTime.UtcNow,
                SubTotalAmount = subTotal,
                TaxRate = taxRate,
                TaxAmount = taxAmount,
                TotalAmount = totalAmount,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = dueDate,
                CreatedAt = DateTime.UtcNow,
                Items = invoiceItems
            };

            await _context.PlatformInvoices.AddAsync(invoice, cancellationToken);

            // Audit log
            var actorUserId = command.CurrentUserId > 0 ? command.CurrentUserId : 1; // Default to SuperAdmin 1
            var adminUser = await _context.Customer
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == actorUserId, cancellationToken);

            if (adminUser != null)
            {
                var auditLog = new TenantAuditLog
                {
                    TenantId = req.TenantId,
                    ActorUserId = adminUser.Id,
                    Action = "INVOICE_GENERATED",
                    Details = $"Generated platform invoice {invoice.InvoiceNumber} for ₹{totalAmount:N2} (Subtotal: ₹{subTotal:N2}, 18% GST: ₹{taxAmount:N2}). Due: {dueDate:yyyy-MM-dd}.",
                    CreatedAt = DateTime.UtcNow
                };
                await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);
            }

            await _context.SaveChangesAsync(cancellationToken);

            var dto = new PlatformInvoiceDto
            {
                InvoiceId = invoice.InvoiceId,
                TenantId = invoice.TenantId,
                TenantName = tenant.StoreName,
                TenantSlug = tenant.Slug,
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

            return new GenericResponse<PlatformInvoiceDto>
            {
                Success = true,
                Message = $"Platform invoice {invoice.InvoiceNumber} created successfully.",
                Content = dto
            };
        }
    }
}
