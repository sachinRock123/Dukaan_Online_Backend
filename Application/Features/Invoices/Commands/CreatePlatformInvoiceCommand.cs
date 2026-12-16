using Application.DTO;
using Application.Features.Invoices.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Invoices.Commands
{
    public class CreatePlatformInvoiceCommand : IRequest<GenericResponse<PlatformInvoiceDto>>
    {
        public CreatePlatformInvoiceRequest Request { get; set; }
        public int CurrentUserId { get; set; }

        public CreatePlatformInvoiceCommand(CreatePlatformInvoiceRequest request, int currentUserId = 0)
        {
            Request = request;
            CurrentUserId = currentUserId;
        }
    }
}
