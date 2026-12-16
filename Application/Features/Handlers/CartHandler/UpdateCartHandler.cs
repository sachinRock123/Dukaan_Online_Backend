using Application.DTO;
using Application.Features.CartFeature.Commands;
using Application.Interfaces.IRepository;
using AutoMapper;
using Domain.Entities;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;
using CartEntity = Domain.Entities.Cart;

namespace Application.Features.Handlers.CartHandler
{
    public class UpdateCartHandler(IUnitOfWork _unitOfWork, IMapper _mapper) 
        : IRequestHandler<UpdateCartCommand, GenericResponse<CartDto>>
    {
        public async Task<GenericResponse<CartDto>> Handle(UpdateCartCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var cartDto = request?.GetCartDto();
                if (cartDto != null && cartDto.CartId > 0)
                {
                    CartEntity findCartItem = await _unitOfWork.cartRepository.GetByIdAsync(cartDto.CartId, cancellationToken);
                    if (findCartItem != null)
                    {
                        if (cartDto.Quantity < 1 || cartDto.Quantity > 5)
                        {
                            return new GenericResponse<CartDto>
                            {
                                Content = null,
                                Error = "Invalid quantity",
                                Message = "Quantity must be between 1 and 5.",
                                Success = false
                            };
                        }

                        var variants = await _unitOfWork.productVariantRepository.GetByProductIdAsync(findCartItem.ProductId, cancellationToken);
                        var maxAvailableStock = variants?.Any() == true ? variants.Max(v => v.Inventory) : 0;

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

                        if (cartDto.Quantity > maxAvailableStock)
                        {
                            return new GenericResponse<CartDto>
                            {
                                Content = null,
                                Error = "Insufficient stock",
                                Message = $"Cannot set quantity to {cartDto.Quantity}. Only {maxAvailableStock} items available in stock.",
                                Success = false
                            };
                        }

                        var updateCartBinding = _mapper.Map(cartDto, findCartItem);
                        await _unitOfWork.cartRepository.UpdateAsync(updateCartBinding);
                        await _unitOfWork.cartRepository.SaveAsync(cancellationToken);

                        return new GenericResponse<CartDto> 
                        { 
                            Content = cartDto, 
                            Error = null, 
                            Message = "Cart Updated Successfully", 
                            Success = true 
                        };
                    }
                    return new GenericResponse<CartDto> 
                    { 
                        Content = null, 
                        Error = "Error while finding record", 
                        Message = $"No record found with the given Cart Id {cartDto.CartId}", 
                        Success = false 
                    };
                }
                return new GenericResponse<CartDto> { Content = null, Error = "Enter valid data", Message = "Please enter valid data", Success = false };
            }
            catch (Exception ex)
            {
                return new GenericResponse<CartDto>
                {
                    Content = null,
                    Error = ex.Message,
                    Message = "An error occurred while updating cart",
                    Success = false
                };
            }
        }
    }
}
