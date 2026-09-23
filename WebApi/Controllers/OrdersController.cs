using Domain.Entities;
using InfraStructure.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using static Application.DTO.Auth;

namespace WebApi.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController(ApplicationDbContext dbContext) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetOrders(CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            var orders = await dbContext.Order
                .Where(order => order.CustomerId == customerId.Value)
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

            return Ok(CreateResponse(true, "Orders fetched successfully.", orders.Select(ToDto).ToList()));
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(CreateResponse<string>(false, "Invalid session. Please sign in again."));
            }

            if (request.CustomerId != customerId.Value)
            {
                return Forbid();
            }

            if (request.Items.Count == 0 || request.Total <= 0)
            {
                return BadRequest(CreateResponse<string>(false, "Order details are invalid."));
            }

            var productIds = request.Items.Select(item => item.ProductId).Distinct().ToList();
            var products = await dbContext.Product
                .Where(product => productIds.Contains(product.ProductId))
                .ToDictionaryAsync(product => product.ProductId, cancellationToken);

            if (products.Count != productIds.Count)
            {
                return BadRequest(CreateResponse<string>(false, "One or more order products were not found."));
            }

            var order = new Order
            {
                CustomerId = customerId.Value,
                OrderDate = DateTime.UtcNow,
                Total = request.Total,
                Subtotal = request.Subtotal,
                ShippingCost = request.ShippingCost,
                Tax = request.Tax,
                Status = string.IsNullOrWhiteSpace(request.Status) ? "Paid" : request.Status.Trim(),
                DeliveryAddress = request.DeliveryAddress?.Trim(),
                RazorpayOrderId = request.RazorpayOrderId?.Trim(),
                PaymentId = request.PaymentId?.Trim(),
                Currency = string.IsNullOrWhiteSpace(request.Currency) ? "INR" : request.Currency.Trim(),
                OrderItems = request.Items.Select(item => new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = item.Price
                }).ToList()
            };

            dbContext.Order.Add(order);
            await dbContext.SaveChangesAsync(cancellationToken);

            var savedOrder = await dbContext.Order
                .Include(item => item.OrderItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.ProductVariants)
                            .ThenInclude(variant => variant.Color)
                .Include(item => item.OrderItems)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.ProductVariants)
                            .ThenInclude(variant => variant.ProductVariantSizes)
                .FirstAsync(item => item.OrderId == order.OrderId, cancellationToken);

            return Ok(CreateResponse(true, "Order saved successfully.", ToDto(savedOrder)));
        }

        private int? GetCurrentCustomerId()
        {
            var customerIdValue = User.FindFirst("userId")?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(customerIdValue, out var customerId) ? customerId : null;
        }

        private static OrderResponse ToDto(Order order)
        {
            return new OrderResponse
            {
                OrderId = order.OrderId,
                CustomerId = order.CustomerId,
                OrderDate = order.OrderDate,
                Total = order.Total,
                Subtotal = order.Subtotal,
                ShippingCost = order.ShippingCost,
                Tax = order.Tax,
                Status = order.Status,
                DeliveryAddress = order.DeliveryAddress,
                RazorpayOrderId = order.RazorpayOrderId,
                PaymentId = order.PaymentId,
                Currency = order.Currency,
                Items = order.OrderItems.Select(ToItemDto).ToList()
            };
        }

        private static OrderItemResponse ToItemDto(OrderItem item)
        {
            var variant = item.Product.ProductVariants?.FirstOrDefault();

            return new OrderItemResponse
            {
                ProductId = item.ProductId,
                ProductVariantId = variant?.ProductVariantId,
                ProductName = item.Product.Name,
                ProductDescription = item.Product.Description,
                Quantity = item.Quantity,
                Price = item.Price,
                ColorName = variant?.Color?.ColorName,
                SizeName = variant?.ProductVariantSizes?.FirstOrDefault()?.SizeId.ToString(),
                ImageUrl = variant?.Image?.FirstOrDefault()
            };
        }

        private static GenericResponse<T> CreateResponse<T>(bool success, string message, T? content = default)
        {
            return new GenericResponse<T>
            {
                Success = success,
                Message = message,
                Content = content
            };
        }
    }

    public class CreateOrderRequest
    {
        public int CustomerId { get; set; }
        public decimal Total { get; set; }
        public decimal Subtotal { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal Tax { get; set; }
        public string? Status { get; set; }
        public string? DeliveryAddress { get; set; }
        public string? RazorpayOrderId { get; set; }
        public string? PaymentId { get; set; }
        public string? Currency { get; set; }
        public List<CreateOrderItemRequest> Items { get; set; } = [];
    }

    public class CreateOrderItemRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }

    public class OrderResponse
    {
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal Total { get; set; }
        public decimal Subtotal { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal Tax { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? DeliveryAddress { get; set; }
        public string? RazorpayOrderId { get; set; }
        public string? PaymentId { get; set; }
        public string? Currency { get; set; }
        public List<OrderItemResponse> Items { get; set; } = [];
    }

    public class OrderItemResponse
    {
        public int ProductId { get; set; }
        public int? ProductVariantId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductDescription { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public string? ColorName { get; set; }
        public string? SizeName { get; set; }
        public string? ImageUrl { get; set; }
    }
}
