using Application.DTO;
using Application.Features.CartFeature.Commands;
using Application.Interfaces.IRepository;
using AutoMapper;
using Domain.Entities;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;
using CartEntity = Domain.Entities.Cart;

namespace Application.Features.Handlers.CartHandler
{
    public class CreateCartHandler(IUnitOfWork _unitOfWork, IMapper mapper) 
        : IRequestHandler<AddToCartCommand, GenericResponse<CartDto>>
    {
        public async Task<GenericResponse<CartDto>> Handle(AddToCartCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var cartDto = request?.GetCartDto();
                if (cartDto != null && cartDto.ProductId > 0 && cartDto.CustomerId > 0)
                {
                    // 1. Authoritative inventory verification
                    var variants = await _unitOfWork.productVariantRepository.GetByProductIdAsync(cartDto.ProductId, cancellationToken);
                    if (variants == null || !variants.Any())
                    {
                        return new GenericResponse<CartDto>
                        {
                            Content = null,
                            Error = "Product unavailable",
                            Message = "The requested product is not available.",
                            Success = false
                        };
                    }

                    var maxAvailableStock = variants.Max(v => v.Inventory);
                    if (maxAvailableStock <= 0)
                    {
                        return new GenericResponse<CartDto>
                        {
                            Content = null,
                            Error = "Out of stock",
                            Message = "This product is currently out of stock.",
                            Success = false
                        };
                    }

                    CartEntity cart = mapper.Map<CartEntity>(cartDto);
                    if (cart != null)
                    {
                        var existingCartItems = await _unitOfWork.cartRepository.GetCartByCustomerIdAsync(cart.CustomerId, cancellationToken);
                        var existingProduct = existingCartItems.FirstOrDefault(x => x.ProductId == cart.ProductId);

                        if (existingProduct != null)
                        {
                            var additionalQty = cart.Quantity > 0 ? cart.Quantity : 1;
                            var targetQty = existingProduct.Quantity + additionalQty;

                            if (existingProduct.Quantity >= 5 || targetQty > 5)
                            {
                                return new GenericResponse<CartDto> 
                                { 
                                    Content = mapper.Map<CartDto>(existingProduct), 
                                    Error = "Exceeding quantity", 
                                    Message = "Exceed quantity of same product (maximum 5 items).", 
                                    Success = false 
                                };
                            }

                            if (targetQty > maxAvailableStock)
                            {
                                return new GenericResponse<CartDto>
                                {
                                    Content = mapper.Map<CartDto>(existingProduct),
                                    Error = "Insufficient stock",
                                    Message = $"Cannot add more items. Only {maxAvailableStock} items available in stock.",
                                    Success = false
                                };
                            }

                            existingProduct.Quantity = targetQty;

                            await _unitOfWork.cartRepository.UpdateAsync(existingProduct);
                            await _unitOfWork.cartRepository.SaveAsync(cancellationToken);

                            return new GenericResponse<CartDto> 
                            { 
                                Content = mapper.Map<CartDto>(existingProduct), 
                                Error = null, 
                                Message = "Item added successfully", 
                                Success = true 
                            };
                        }
                        else
                        {
                            var initialQty = cart.Quantity > 0 ? cart.Quantity : 1;
                            if (initialQty > maxAvailableStock)
                            {
                                return new GenericResponse<CartDto>
                                {
                                    Content = null,
                                    Error = "Insufficient stock",
                                    Message = $"Only {maxAvailableStock} items available in stock.",
                                    Success = false
                                };
                            }

                            cart.Quantity = Math.Clamp(initialQty, 1, 5);
                            await _unitOfWork.cartRepository.InsertAsync(cart);
                            await _unitOfWork.cartRepository.SaveAsync(cancellationToken);

                            return new GenericResponse<CartDto> 
                            { 
                                Content = mapper.Map<CartDto>(cart), 
                                Error = null, 
                                Message = "Item added successfully", 
                                Success = true 
                            };
                        }
                    }
                    return new GenericResponse<CartDto> { Content = null, Error = "Error occurred", Message = "Error occurred while saving the data", Success = false };
                }
                return new GenericResponse<CartDto> { Content = null, Error = "Enter valid data", Message = "Please enter valid data", Success = false };
            }
            catch (Exception ex)
            {
                return new GenericResponse<CartDto>
                {
                    Content = null,
                    Error = ex.Message,
                    Message = "An error occurred while adding to cart",
                    Success = false
                };
            }
        }
    }
}
