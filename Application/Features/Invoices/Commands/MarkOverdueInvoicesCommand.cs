using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Invoices.Commands
{
    public class MarkOverdueInvoicesCommand : IRequest<GenericResponse<int>>
    {
        public int? TenantId { get; set; }
        public int CurrentUserId { get; set; }

        public MarkOverdueInvoicesCommand(int? tenantId = null, int currentUserId = 0)
        {
            TenantId = tenantId;
            CurrentUserId = currentUserId;
        }
    }
}
