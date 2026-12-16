using Application.DTO;
using Application.Features.Invoices.DTOs;
using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.Invoices.Queries
{
    public class GetPlatformInvoicesQuery : IRequest<GenericResponse<List<PlatformInvoiceDto>>>
    {
        public int? TenantId { get; set; }
        public string? Status { get; set; }
        public string? SearchTerm { get; set; }
        public bool IsSuperAdmin { get; set; }
        public int RequestingTenantId { get; set; }

        public GetPlatformInvoicesQuery(int? tenantId = null, string? status = null, string? searchTerm = null, bool isSuperAdmin = false, int requestingTenantId = 0)
        {
            TenantId = tenantId;
            Status = status;
            SearchTerm = searchTerm;
            IsSuperAdmin = isSuperAdmin;
            RequestingTenantId = requestingTenantId;
        }
    }
}
