using Application.DTO;
using Application.Features.Invoices.DTOs;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Invoices.Queries
{
    public class GetPlatformInvoiceByIdQueryHandler : IRequestHandler<GetPlatformInvoiceByIdQuery, GenericResponse<PlatformInvoiceDto>>
    {
        private readonly IApplicationDbcontext _context;

        public GetPlatformInvoiceByIdQueryHandler(IApplicationDbcontext context)
        {
            _context = context;
        }

        public async Task<GenericResponse<PlatformInvoiceDto>> Handle(GetPlatformInvoiceByIdQuery query, CancellationToken cancellationToken)
        {
            var invoice = await _context.PlatformInvoices
                .IgnoreQueryFilters()
                .Include(i => i.Tenant)
                .Include(i => i.Items)
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.InvoiceId == query.InvoiceId, cancellationToken);

            if (invoice == null)
            {
                return new GenericResponse<PlatformInvoiceDto>
                {
                    Success = false,
                    Message = $"Platform invoice #{query.InvoiceId} was not found."
                };
            }

            // Tenant boundary check for non-superadmins:
            if (!query.IsSuperAdmin)
            {
                var effectiveTenantId = query.RequestingTenantId > 0 ? query.RequestingTenantId : _context.CurrentTenantId;
                if (effectiveTenantId > 0 && invoice.TenantId != effectiveTenantId)
                {
                    return new GenericResponse<PlatformInvoiceDto>
                    {
                        Success = false,
                        Message = "Unauthorized: You do not have access to this tenant's invoices."
                    };
                }
            }

            var dto = new PlatformInvoiceDto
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
                Items = invoice.Items.Select(item => new PlatformInvoiceItemDto
                {
                    InvoiceItemId = item.InvoiceItemId,
                    InvoiceId = item.InvoiceId,
                    Description = item.Description,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Amount = item.Amount
                }).ToList()
            };

            return new GenericResponse<PlatformInvoiceDto>
            {
                Success = true,
                Message = $"Platform invoice #{invoice.InvoiceNumber} retrieved.",
                Content = dto
            };
        }
    }
}
