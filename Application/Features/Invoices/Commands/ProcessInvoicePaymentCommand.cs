using Application.DTO;
using Application.Features.Invoices.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Invoices.Commands
{
    public class ProcessInvoicePaymentCommand : IRequest<GenericResponse<PlatformInvoiceDto>>
    {
        public int? InvoiceId { get; set; }
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string RazorpayOrderId { get; set; } = string.Empty;
        public int CurrentUserId { get; set; }

        public ProcessInvoicePaymentCommand(int? invoiceId, string razorpayPaymentId, string razorpayOrderId, int currentUserId = 0)
        {
            InvoiceId = invoiceId;
            RazorpayPaymentId = razorpayPaymentId;
            RazorpayOrderId = razorpayOrderId;
            CurrentUserId = currentUserId;
        }
    }
}
