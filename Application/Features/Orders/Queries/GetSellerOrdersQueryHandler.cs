using Application.Features.Orders.DTOs;
using Application.Features.Orders.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Queries
{
    public class GetSellerOrdersQueryHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<GetSellerOrdersQuery, GenericResponse<List<OrderResponse>>>
    {
        public async Task<GenericResponse<List<OrderResponse>>> Handle(GetSellerOrdersQuery request, CancellationToken cancellationToken)
        {
            var query = dbContext.Order
                .Include(order => order.Customer)
                .Include(order => order.OrderItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.ProductVariants)
                            .ThenInclude(variant => variant.Color)
                .Include(order => order.OrderItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.ProductVariants)
                            .ThenInclude(variant => variant.ProductVariantSizes)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Status) && !request.Status.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                var s = request.Status.Trim().ToLowerInvariant();
                if (s == "paid" || s == "placed" || s == "pending")
                {
                    query = query.Where(o => o.Status == "Paid" || o.Status == "Placed" || o.Status == "Pending");
                }
                else
                {
                    query = query.Where(o => o.Status.ToLower() == s);
                }
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim().ToLowerInvariant();
                query = query.Where(o =>
                    o.OrderId.ToString().Contains(term) ||
                    (o.Customer != null && (o.Customer.FirstName.ToLower().Contains(term) ||
                                            o.Customer.LastName.ToLower().Contains(term) ||
                                            o.Customer.Email.ToLower().Contains(term))) ||
                    (o.TrackingNumber != null && o.TrackingNumber.ToLower().Contains(term)) ||
                    (o.Courier != null && o.Courier.ToLower().Contains(term)));
            }

            var orders = await query
                .OrderByDescending(order => order.OrderDate)
                .ToListAsync(cancellationToken);

            return new GenericResponse<List<OrderResponse>>
            {
                Success = true,
                Message = "Seller orders fetched successfully.",
                Content = orders.Select(o => o.ToDto()).ToList()
            };
        }
    }
}
