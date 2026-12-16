using Application.DTO;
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
    public class MarkOverdueInvoicesCommandHandler : IRequestHandler<MarkOverdueInvoicesCommand, GenericResponse<int>>
    {
        private readonly IApplicationDbcontext _context;

        public MarkOverdueInvoicesCommandHandler(IApplicationDbcontext context)
        {
            _context = context;
        }

        public async Task<GenericResponse<int>> Handle(MarkOverdueInvoicesCommand command, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            var query = _context.PlatformInvoices
                .IgnoreQueryFilters()
                .Include(i => i.Tenant)
                .Where(i => i.Status == PlatformInvoiceStatus.Sent && i.DueDate < now);

            if (command.TenantId.HasValue && command.TenantId.Value > 0)
            {
                query = query.Where(i => i.TenantId == command.TenantId.Value);
            }

            var overdueInvoices = await query.ToListAsync(cancellationToken);
            if (!overdueInvoices.Any())
            {
                return new GenericResponse<int>
                {
                    Success = true,
                    Message = "No past-due invoices found.",
                    Content = 0
                };
            }

            var actorUserId = command.CurrentUserId > 0 ? command.CurrentUserId : 1;
            var actor = await _context.Customer
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == actorUserId, cancellationToken);

            foreach (var invoice in overdueInvoices)
            {
                invoice.Status = PlatformInvoiceStatus.Overdue;

                if (actor != null)
                {
                    var auditLog = new TenantAuditLog
                    {
                        TenantId = invoice.TenantId,
                        ActorUserId = actor.Id,
                        Action = "INVOICE_OVERDUE",
                        Details = $"Platform invoice #{invoice.InvoiceNumber} of ₹{invoice.TotalAmount:N2} marked as Overdue. Due date was {invoice.DueDate:yyyy-MM-dd}.",
                        CreatedAt = DateTime.UtcNow
                    };
                    await _context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<int>
            {
                Success = true,
                Message = $"Updated {overdueInvoices.Count} invoice(s) to Overdue status.",
                Content = overdueInvoices.Count
            };
        }
    }
}
