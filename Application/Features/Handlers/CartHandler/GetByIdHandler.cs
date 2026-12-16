using Application.DTO;
using Application.Features.CartFeature.Queries;
using Application.Interfaces.IRepository;
using Domain.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;
using CartEntity = Domain.Entities.Cart;

namespace Application.Features.Handlers.CartHandler
{
    public class GetByIdHandler(IUnitOfWork _unitOfWork)
        : IRequestHandler<GetCartByCustomerIdQuery, GenericResponse<List<CartDto>>>
    {
        public async Task<GenericResponse<List<CartDto>>> Handle(GetCartByCustomerIdQuery request, CancellationToken cancellationToken)
        {
            try
            {
                if (request != null && request.CustomerId > 0)
                {
                    List<CartEntity> cartList = await _unitOfWork.cartRepository.GetCartByCustomerIdAsync(request.CustomerId, cancellationToken);
                    if (cartList != null && cartList.Count > 0)
                    {
                        var dto = cartList.Select(cart => new CartDto
                        {
                            CartId = cart.CartId,
                            CustomerId = cart.CustomerId,
                            ProductId = cart.ProductId,
                            Quantity = cart.Quantity,
                        }).ToList();

                        return new GenericResponse<List<CartDto>>
                        {
                            Content = dto,
                            Error = null,
                            Message = "Cart item retrieved successfully.",
                            Success = true
                        };
                    }

                    return new GenericResponse<List<CartDto>>
                    {
                        Content = new List<CartDto>(),
                        Error = null,
                        Message = $"No cart found for customer {request.CustomerId}",
                        Success = true
                    };
                }

                return new GenericResponse<List<CartDto>>
                {
                    Content = new List<CartDto>(),
                    Error = "Invalid Data",
                    Message = "Provided customer ID is invalid.",
                    Success = false
                };
            }
            catch (Exception ex)
            {
                return new GenericResponse<List<CartDto>>
                {
                    Content = null,
                    Error = ex.Message,
                    Message = "An error occurred while retrieving cart",
                    Success = false
                };
            }
        }
    }
}
