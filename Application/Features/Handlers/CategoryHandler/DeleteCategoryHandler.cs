using Application.Features.Categories.Commands;
using Application.Interfaces.IRepository;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Handlers.CategoryHandler
{
    public class DeleteCategoryHandler(IUnitOfWork unitOfWork) 
        : IRequestHandler<DeleteCategoryCommand, GenericResponse<string>>
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));

        public async Task<GenericResponse<string>> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
        {
            if (request == null || request.CategoryId <= 0)
            {
                return CreateErrorResponse("Please enter valid data", "Enter valid data");
            }

            try
            {
                var category = await _unitOfWork.categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
                if (category == null)
                {
                    return CreateErrorResponse($"No record found with the given Category Id {request.CategoryId}", "Not Found");
                }

                await _unitOfWork.categoryRepository.DeleteAsync(request.CategoryId, cancellationToken);
                await _unitOfWork.categoryRepository.SaveAsync(cancellationToken);

                return new GenericResponse<string>
                {
                    Content = null,
                    Error = null,
                    Message = "Category deleted successfully.",
                    Success = true
                };
            }
            catch (Exception ex)
            {
                return CreateErrorResponse("An error occurred while deleting category", ex.Message);
            }
        }

        private static GenericResponse<string> CreateErrorResponse(string message, string? error)
        {
            return new GenericResponse<string>
            {
                Content = null,
                Error = error,
                Message = message,
                Success = false
            };
        }
    }
}
