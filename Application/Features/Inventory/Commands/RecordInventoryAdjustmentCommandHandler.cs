using Application.Common.Interfaces;
using Application.Features.Inventory.Commands;
using Application.Features.Inventory.DTOs;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Inventory.Commands
{
    public class RecordInventoryAdjustmentCommandHandler(
        IApplicationDbcontext dbContext,
        ITenantContext tenantContext)
        : IRequestHandler<RecordInventoryAdjustmentCommand, GenericResponse<InventoryTransactionDto>>
    {
        public async Task<GenericResponse<InventoryTransactionDto>> Handle(
            RecordInventoryAdjustmentCommand command,
            CancellationToken cancellationToken)
        {
            var req = command.Request;
            if (req == null)
            {
                return new GenericResponse<InventoryTransactionDto>
                {
                    Success = false,
                    Message = "Adjustment request cannot be null."
                };
            }

            if (req.ProductVariantId <= 0)
            {
                return new GenericResponse<InventoryTransactionDto>
                {
                    Success = false,
                    Message = "Valid ProductVariantId is required."
                };
            }

            if (req.QuantityDelta == 0)
            {
                return new GenericResponse<InventoryTransactionDto>
                {
                    Success = false,
                    Message = "Quantity delta must be non-zero (positive for stock-in, negative for write-offs/damage)."
                };
            }

            var variant = await dbContext.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Color)
                .Include(v => v.ProductVariantSizes)
                    .ThenInclude(s => s.Size)
                .FirstOrDefaultAsync(v => v.ProductVariantId == req.ProductVariantId, cancellationToken);

            if (variant == null)
            {
                return new GenericResponse<InventoryTransactionDto>
                {
                    Success = false,
                    Message = $"Product variant #{req.ProductVariantId} not found in this store."
                };
            }

            var activeTenantId = tenantContext.CurrentTenantId ?? variant.Product?.TenantId ?? 1;

            // Prevent negative inventory on reductions unless audit correction
            var resultingStock = variant.Inventory + req.QuantityDelta;
            if (resultingStock < 0 && req.TransactionType != InventoryTransactionType.AuditCorrection)
            {
                return new GenericResponse<InventoryTransactionDto>
                {
                    Success = false,
                    Message = $"Cannot reduce stock by {Math.Abs(req.QuantityDelta)} units. Current inventory is only {variant.Inventory}."
                };
            }

            if (resultingStock < 0)
            {
                resultingStock = 0;
            }

            // Atomically update variant inventory
            variant.Inventory = resultingStock;
            if (req.UnitCostPrice.HasValue && req.UnitCostPrice.Value > 0)
            {
                variant.CostPrice = req.UnitCostPrice.Value;
            }

            var costPrice = req.UnitCostPrice ?? variant.CostPrice;
            var referenceNum = !string.IsNullOrWhiteSpace(req.ReferenceNumber)
                ? req.ReferenceNumber.Trim()
                : $"ADJ-{DateTime.UtcNow:yyyyMMddHHmmss}-{variant.ProductVariantId}";

            var tx = new InventoryTransaction
            {
                TenantId = activeTenantId,
                ProductVariantId = variant.ProductVariantId,
                TransactionType = req.TransactionType,
                QuantityDelta = req.QuantityDelta,
                ResultingStock = resultingStock,
                UnitCostPrice = costPrice > 0 ? costPrice : null,
                ReferenceNumber = referenceNum,
                Notes = req.Notes?.Trim() ?? $"{req.TransactionType} manual adjustment",
                RecordedByUserId = command.UserId,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.InventoryTransactions.AddAsync(tx, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            var sizeName = variant.ProductVariantSizes?.FirstOrDefault()?.Size?.SizeName ?? "Default";
            var colorName = variant.Color?.ColorName ?? "Standard";

            var dto = new InventoryTransactionDto
            {
                TransactionId = tx.TransactionId,
                TenantId = tx.TenantId,
                ProductVariantId = tx.ProductVariantId,
                ProductId = variant.ProductId,
                ProductName = variant.Product?.Name ?? "Product",
                SKU = variant.VariantSKU ?? variant.Product?.SKU ?? "SKU",
                Size = sizeName,
                Color = colorName,
                TransactionType = tx.TransactionType,
                QuantityDelta = tx.QuantityDelta,
                ResultingStock = tx.ResultingStock,
                UnitCostPrice = tx.UnitCostPrice,
                ReferenceNumber = tx.ReferenceNumber,
                Notes = tx.Notes,
                RecordedByUserId = tx.RecordedByUserId,
                CreatedAt = tx.CreatedAt
            };

            return new GenericResponse<InventoryTransactionDto>
            {
                Success = true,
                Message = $"Inventory successfully adjusted. New stock: {resultingStock} units.",
                Content = dto
            };
        }
    }
}
