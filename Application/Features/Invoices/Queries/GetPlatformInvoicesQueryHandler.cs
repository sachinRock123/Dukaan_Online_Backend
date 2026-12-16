using Application.DTO;
using Application.Features.Invoices.DTOs;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Invoices.Queries
{
    public class GetPlatformInvoicesQueryHandler : IRequestHandler<GetPlatformInvoicesQuery, GenericResponse<List<PlatformInvoiceDto>>>
    {
        private readonly IApplicationDbcontext _context;

        public GetPlatformInvoicesQueryHandler(IApplicationDbcontext context)
        {
            _context = context;
        }

        public async Task<GenericResponse<List<PlatformInvoiceDto>>> Handle(GetPlatformInvoicesQuery query, CancellationToken cancellationToken)
        {
            var baseQuery = _context.PlatformInvoices
                .IgnoreQueryFilters()
                .Include(i => i.Tenant)
                .Include(i => i.Items)
                .AsNoTracking()
                .AsQueryable();

            // Tenant isolation enforcement:
            if (!query.IsSuperAdmin)
            {
                var effectiveTenantId = query.RequestingTenantId > 0 ? query.RequestingTenantId : _context.CurrentTenantId;
                if (effectiveTenantId <= 0)
                {
                    return new GenericResponse<List<PlatformInvoiceDto>>
                    {
                        Success = false,
                        Message = "Tenant identity could not be resolved.",
                        Content = new List<PlatformInvoiceDto>()
                    };
                }
                baseQuery = baseQuery.Where(i => i.TenantId == effectiveTenantId);
            }
            else if (query.TenantId.HasValue && query.TenantId.Value > 0)
            {
                baseQuery = baseQuery.Where(i => i.TenantId == query.TenantId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                if (Enum.TryParse<PlatformInvoiceStatus>(query.Status.Trim(), true, out var parsedStatus))
                {
                    baseQuery = baseQuery.Where(i => i.Status == parsedStatus);
                }
            }

            if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            {
                var term = query.SearchTerm.Trim().ToLower();
                baseQuery = baseQuery.Where(i =>
                    i.InvoiceNumber.ToLower().Contains(term) ||
                    (i.Tenant != null && i.Tenant.StoreName.ToLower().Contains(term)) ||
                    (i.Tenant != null && i.Tenant.Slug.ToLower().Contains(term)));
            }

            var invoices = await baseQuery
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync(cancellationToken);

            var dtos = invoices.Select(invoice => new PlatformInvoiceDto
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
            }).ToList();

            return new GenericResponse<List<PlatformInvoiceDto>>
            {
                Success = true,
                Message = $"Retrieved {dtos.Count} platform invoice(s).",
                Content = dtos
            };
        }
    }
}
