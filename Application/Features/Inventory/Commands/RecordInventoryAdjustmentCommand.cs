using Application.Features.Inventory.DTOs;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Inventory.Commands
{
    public class RecordInventoryAdjustmentCommand(
        RecordInventoryAdjustmentRequest request,
        int? userId = null)
        : IRequest<GenericResponse<InventoryTransactionDto>>
    {
        public RecordInventoryAdjustmentRequest Request { get; } = request;
        public int? UserId { get; } = userId;
    }
}
