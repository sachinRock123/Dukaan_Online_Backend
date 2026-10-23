using Application.Features.Returns.DTOs;
using Domain.Entities;
using System.Linq;

namespace Application.Features.Returns.Mappers
{
    public static class ReturnMappingExtensions
    {
        public static ReturnResponseDto ToDto(this ReturnRequest r, Order? o)
        {
            var customerName = r.Customer != null 
                ? $"{r.Customer.FirstName} {r.Customer.LastName}".Trim() 
                : (o?.Customer != null ? $"{o.Customer.FirstName} {o.Customer.LastName}".Trim() : null);

            return new ReturnResponseDto
            {
                ReturnRequestId = r.ReturnRequestId,
                TenantId = r.TenantId,
                OrderId = r.OrderId,
                CustomerId = r.CustomerId,
                CustomerName = customerName,
                CustomerEmail = r.Customer?.Email ?? o?.Customer?.Email,
                Reason = r.Reason,
                CustomerNotes = r.CustomerNotes,
                ProofImageUrl = r.ProofImageUrl,
                ReturnType = r.ReturnType.ToString(),
                Status = r.Status.ToString(),
                RefundAmount = r.RefundAmount,
                RefundTransactionId = r.RefundTransactionId,
                ExchangeSizeRequested = r.ExchangeSizeRequested,
                MerchantNotes = r.MerchantNotes,
                AdminNotes = r.AdminNotes,
                RequestedAt = r.RequestedAt,
                ApprovedAt = r.ApprovedAt,
                ReceivedAt = r.ReceivedAt,
                ResolvedAt = r.ResolvedAt,
                Items = r.ReturnItems.Select(ri => new ReturnItemResponseDto
                {
                    ReturnRequestItemId = ri.ReturnRequestItemId,
                    OrderItemId = ri.OrderItemId,
                    ProductId = ri.ProductId,
                    ProductName = ri.Product?.Name ?? $"Item #{ri.ProductId}",
                    ProductVariantId = ri.ProductVariantId,
                    Quantity = ri.Quantity,
                    UnitPrice = ri.UnitPrice,
                    ImageUrl = ri.Product?.ProductVariants?.FirstOrDefault()?.Image?.FirstOrDefault()
                }).ToList()
            };
        }
    }
}
