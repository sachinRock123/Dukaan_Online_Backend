using Application.Common.Interfaces;
using Application.Features.Inventory.DTOs;
using Application.Features.Inventory.Queries;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Inventory.Queries
{
    public class GetInventoryLedgerQueryHandler(
        IApplicationDbcontext dbContext,
        ITenantContext tenantContext)
        : IRequestHandler<GetInventoryLedgerQuery, GenericResponse<InventoryLedgerResponse>>
    {
        public async Task<GenericResponse<InventoryLedgerResponse>> Handle(
            GetInventoryLedgerQuery query,
            CancellationToken cancellationToken)
        {
            var isSuperAdmin = tenantContext.IsSuperAdminRequest;
            var currentTenantId = tenantContext.CurrentTenantId;

            var baseQuery = dbContext.InventoryTransactions
                .Include(t => t.ProductVariant)
                    .ThenInclude(v => v!.Product)
                .Include(t => t.ProductVariant)
                    .ThenInclude(v => v!.Color)
                .Include(t => t.ProductVariant)
                    .ThenInclude(v => v!.ProductVariantSizes)
                        .ThenInclude(s => s.Size)
                .AsQueryable();

            if (!isSuperAdmin && currentTenantId.HasValue)
            {
                baseQuery = baseQuery.Where(t => t.TenantId == currentTenantId.Value);
            }

            if (query.ProductVariantId.HasValue && query.ProductVariantId.Value > 0)
            {
                baseQuery = baseQuery.Where(t => t.ProductVariantId == query.ProductVariantId.Value);
            }

            if (query.ProductId.HasValue && query.ProductId.Value > 0)
            {
                baseQuery = baseQuery.Where(t => t.ProductVariant != null && t.ProductVariant.ProductId == query.ProductId.Value);
            }

            if (query.TransactionType.HasValue)
            {
                baseQuery = baseQuery.Where(t => t.TransactionType == query.TransactionType.Value);
            }

            var totalCount = await baseQuery.CountAsync(cancellationToken);

            var items = await baseQuery
                .OrderByDescending(t => t.CreatedAt)
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            var transactionDtos = items.Select(t =>
            {
                var v = t.ProductVariant;
                var sizeName = v?.ProductVariantSizes?.FirstOrDefault()?.Size?.SizeName ?? "Default";
                var colorName = v?.Color?.ColorName ?? "Standard";

                return new InventoryTransactionDto
                {
                    TransactionId = t.TransactionId,
                    TenantId = t.TenantId,
                    ProductVariantId = t.ProductVariantId,
                    ProductId = v?.ProductId ?? 0,
                    ProductName = v?.Product?.Name ?? "Item",
                    SKU = v?.VariantSKU ?? v?.Product?.SKU ?? $"SKU-{t.ProductVariantId}",
                    Size = sizeName,
                    Color = colorName,
                    TransactionType = t.TransactionType,
                    QuantityDelta = t.QuantityDelta,
                    ResultingStock = t.ResultingStock,
                    UnitCostPrice = t.UnitCostPrice,
                    ReferenceNumber = t.ReferenceNumber,
                    Notes = t.Notes,
                    RecordedByUserId = t.RecordedByUserId,
                    CreatedAt = t.CreatedAt
                };
            }).ToList();

            var response = new InventoryLedgerResponse
            {
                Transactions = transactionDtos,
                TotalCount = totalCount,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            };

            return new GenericResponse<InventoryLedgerResponse>
            {
                Success = true,
                Content = response,
                Message = $"Retrieved {transactionDtos.Count} inventory transactions."
            };
        }
    }
}
