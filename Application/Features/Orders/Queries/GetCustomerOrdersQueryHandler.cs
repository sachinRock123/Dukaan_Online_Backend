using Application.Features.Orders.DTOs;
using Application.Features.Orders.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Orders.Queries
{
    public class GetCustomerOrdersQueryHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<GetCustomerOrdersQuery, GenericResponse<List<OrderResponse>>>
    {
        public async Task<GenericResponse<List<OrderResponse>>> Handle(GetCustomerOrdersQuery request, CancellationToken cancellationToken)
        {
            var orders = await dbContext.Order
                .Where(order => order.CustomerId == request.CustomerId)
                .Include(order => order.Customer)
                .Include(order => order.OrderItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.ProductVariants)
                            .ThenInclude(variant => variant.Color)
                .Include(order => order.OrderItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.ProductVariants)
                            .ThenInclude(variant => variant.ProductVariantSizes)
                .OrderByDescending(order => order.OrderDate)
                .ToListAsync(cancellationToken);

            return new GenericResponse<List<OrderResponse>>
            {
                Success = true,
                Message = "Orders fetched successfully.",
                Content = orders.Select(o => o.ToDto()).ToList()
            };
        }
    }
}
