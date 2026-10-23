using Application.DTO;
using Application.Features.Categories.Commands;
using Application.Interfaces.IRepository;
using AutoMapper;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Handlers.CategoryHandler
{
    public class UpdateCategoryHandler(IUnitOfWork unitOfWork, IMapper mapper) 
        : IRequestHandler<UpdateCategoryCommand, GenericResponse<string>>
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));

        public async Task<GenericResponse<string>> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
        {
            if (request?.Category == null || request.Category.CategoryId <= 0)
            {
                return CreateErrorResponse("Please enter valid data", "Enter valid data");
            }

            var category = await _unitOfWork.categoryRepository.GetByIdAsync(request.Category.CategoryId, cancellationToken);
            if (category == null)
            {
                return CreateErrorResponse($"No record found with the given Category Id {request.Category.CategoryId}", "Error while finding the record");
            }

            _mapper.Map(request.Category, category);
            await _unitOfWork.categoryRepository.UpdateAsync(category);
            await _unitOfWork.categoryRepository.SaveAsync(cancellationToken);

            return new GenericResponse<string>
            {
                Content = "Updated Successfully",
                Message = "Category updated successfully",
                Success = true
            };
        }

        private static GenericResponse<string> CreateErrorResponse(string message, string error)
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
