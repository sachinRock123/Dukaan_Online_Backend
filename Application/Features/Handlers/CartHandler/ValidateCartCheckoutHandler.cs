using Application.Features.Cart.DTOs;
using Application.Features.CartFeature.Queries;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Handlers.CartHandler
{
    public class ValidateCartCheckoutHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<ValidateCartCheckoutQuery, GenericResponse<CartCheckoutValidationResponse>>
    {
        public async Task<GenericResponse<CartCheckoutValidationResponse>> Handle(
            ValidateCartCheckoutQuery request, 
            CancellationToken cancellationToken)
        {
            try
            {
                if (request.CustomerId <= 0)
                {
                    return new GenericResponse<CartCheckoutValidationResponse>
                    {
                        Success = false,
                        Message = "Invalid customer ID.",
                        Content = new CartCheckoutValidationResponse
                        {
                            IsValid = false,
                            Message = "Invalid customer ID."
                        }
                    };
                }

                var cartItems = await dbContext.Cart
                    .Include(c => c.Product)
                        .ThenInclude(p => p.ProductVariants)
                    .Where(c => c.CustomerId == request.CustomerId)
                    .ToListAsync(cancellationToken);

                if (cartItems.Count == 0)
                {
                    return new GenericResponse<CartCheckoutValidationResponse>
                    {
                        Success = true,
                        Message = "Cart is empty.",
                        Content = new CartCheckoutValidationResponse
                        {
                            IsValid = false,
                            Message = "Your shopping bag is empty."
                        }
                    };
                }

                var validationItems = new List<CartCheckoutValidationItem>();

                foreach (var cartItem in cartItems)
                {
                    var product = cartItem.Product;
                    var item = new CartCheckoutValidationItem
                    {
                        CartId = cartItem.CartId,
                        ProductId = cartItem.ProductId,
                        ProductName = product?.Name ?? $"Product #{cartItem.ProductId}",
                        RequestedQuantity = cartItem.Quantity
                    };

                    if (product == null)
                    {
                        item.IsAvailable = false;
                        item.Status = "NotFound";
                        item.AvailableStock = 0;
                        item.CurrentPrice = 0;
                        item.Message = $"Product #{cartItem.ProductId} is no longer available.";
                        validationItems.Add(item);
                        continue;
                    }

                    var variants = product.ProductVariants?.ToList() ?? new();
                    var maxStock = variants.Count > 0 ? variants.Max(v => v.Inventory) : 0;
                    var primaryVariant = variants.FirstOrDefault();
                    var activePrice = (primaryVariant?.SalePrice > 0 ? primaryVariant.SalePrice : primaryVariant?.Price) ?? 0;

                    item.AvailableStock = maxStock;
                    item.CurrentPrice = activePrice;

                    if (maxStock <= 0)
                    {
                        item.IsAvailable = false;
                        item.Status = "OutOfStock";
                        item.Message = $"'{product.Name}' is currently out of stock.";
                    }
                    else if (cartItem.Quantity > maxStock)
                    {
                        item.IsAvailable = false;
                        item.Status = "InsufficientStock";
                        item.Message = $"Only {maxStock} available for '{product.Name}' (you requested {cartItem.Quantity}).";
                    }
                    else
                    {
                        item.IsAvailable = true;
                        item.Status = "Available";
                        item.Message = "In stock";
                    }

                    validationItems.Add(item);
                }

                bool allValid = validationItems.All(i => i.IsAvailable);
                var responseContent = new CartCheckoutValidationResponse
                {
                    IsValid = allValid,
                    Items = validationItems,
                    Message = allValid
                        ? "All cart items are available for checkout."
                        : string.Join("; ", validationItems.Where(i => !i.IsAvailable).Select(i => i.Message))
                };

                return new GenericResponse<CartCheckoutValidationResponse>
                {
                    Success = true,
                    Message = responseContent.Message,
                    Content = responseContent
                };
            }
            catch (Exception ex)
            {
                return new GenericResponse<CartCheckoutValidationResponse>
                {
                    Success = false,
                    Message = $"Error validating cart: {ex.Message}",
                    Content = new CartCheckoutValidationResponse
                    {
                        IsValid = false,
                        Message = "An error occurred while validating your cart."
                    }
                };
            }
        }
    }
}
