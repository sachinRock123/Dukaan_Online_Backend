using Application.DTO;
using Application.Features.Categories.Commands;
using Application.Interfaces.IRepository;
using AutoMapper;
using Domain.Entities;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Handlers.CategoryHandler
{
    public class CreateCategoryHandler(IUnitOfWork unitOfWork, IMapper mapper) 
        : IRequestHandler<CreateCategoryCommand, GenericResponse<CategoryDto>>
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));

        public async Task<GenericResponse<CategoryDto>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
        {
            if (request?.Category == null)
            {
                return CreateErrorResponse("Please enter valid data");
            }

            var category = _mapper.Map<Category>(request.Category);
            await _unitOfWork.categoryRepository.InsertAsync(category);
            await _unitOfWork.categoryRepository.SaveAsync(cancellationToken);

            var createdDto = _mapper.Map<CategoryDto>(category);

            return new GenericResponse<CategoryDto>
            {
                Content = createdDto,
                Message = "Category added successfully",
                Success = true
            };
        }

        private static GenericResponse<CategoryDto> CreateErrorResponse(string message, string error = "Error occurred while saving the data")
        {
            return new GenericResponse<CategoryDto>
            {
                Content = null,
                Error = error,
                Message = message,
                Success = false
            };
        }
    }
}
