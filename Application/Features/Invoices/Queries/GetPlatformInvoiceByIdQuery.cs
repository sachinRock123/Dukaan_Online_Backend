using Application.DTO;
using Application.Features.Invoices.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Invoices.Queries
{
    public class GetPlatformInvoiceByIdQuery : IRequest<GenericResponse<PlatformInvoiceDto>>
    {
        public int InvoiceId { get; set; }
        public bool IsSuperAdmin { get; set; }
        public int RequestingTenantId { get; set; }

        public GetPlatformInvoiceByIdQuery(int invoiceId, bool isSuperAdmin = false, int requestingTenantId = 0)
        {
            InvoiceId = invoiceId;
            IsSuperAdmin = isSuperAdmin;
            RequestingTenantId = requestingTenantId;
        }
    }
}
