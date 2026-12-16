using Application.Features.Inventory.DTOs;
using Domain.Entities;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.Inventory.Queries
{
    public class GetInventoryLedgerQuery(
        int? productVariantId = null,
        int? productId = null,
        InventoryTransactionType? transactionType = null,
        int pageNumber = 1,
        int pageSize = 20)
        : IRequest<GenericResponse<InventoryLedgerResponse>>
    {
        public int? ProductVariantId { get; } = productVariantId;
        public int? ProductId { get; } = productId;
        public InventoryTransactionType? TransactionType { get; } = transactionType;
        public int PageNumber { get; } = pageNumber > 0 ? pageNumber : 1;
        public int PageSize { get; } = pageSize > 0 ? pageSize : 20;
    }
}
