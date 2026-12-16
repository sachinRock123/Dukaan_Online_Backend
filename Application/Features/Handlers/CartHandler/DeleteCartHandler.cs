using Application.Features.CartFeature.Commands;
using Application.Interfaces.IRepository;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Handlers.CartHandler
{
    public class DeleteCartHandler(IUnitOfWork _unitOfWork)
        : IRequestHandler<DeleteCartItemCommand, GenericResponse<string>>
    {
        public async Task<GenericResponse<string>> Handle(DeleteCartItemCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request == null || request.CartId <= 0)
                {
                    return new GenericResponse<string>
                    {
                        Content = null,
                        Error = "Invalid CartId",
                        Message = "Please enter valid cart ID.",
                        Success = false
                    };
                }

                var cartItem = await _unitOfWork.cartRepository.GetByIdAsync(request.CartId, cancellationToken);
                if (cartItem is null)
                {
                    return new GenericResponse<string>
                    {
                        Content = null,
                        Error = "Record not found",
                        Message = $"No cart item found with ID {request.CartId}",
                        Success = false
                    };
                }

                if (request.CustomerId.HasValue && request.CustomerId.Value > 0 && cartItem.CustomerId != request.CustomerId.Value)
                {
                    return new GenericResponse<string>
                    {
                        Content = null,
                        Error = "Unauthorized",
                        Message = "You are not authorized to delete this cart item.",
                        Success = false
                    };
                }

                await _unitOfWork.cartRepository.DeleteAsync(request.CartId, cancellationToken);
                await _unitOfWork.cartRepository.SaveAsync(cancellationToken);

                return new GenericResponse<string>
                {
                    Content = null,
                    Error = null,
                    Message = "Cart item deleted successfully.",
                    Success = true
                };
            }
            catch (Exception ex)
            {
                return new GenericResponse<string>
                {
                    Content = null,
                    Error = ex.Message,
                    Message = "An error occurred while deleting cart item.",
                    Success = false
                };
            }
        }
    }
}
