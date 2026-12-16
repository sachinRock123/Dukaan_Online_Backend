using Application.Features.Brands.Commands;
using Application.Interfaces.IRepository;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Handlers.BrandHandler
{
    public class DeleteBrandHandler(IUnitOfWork _unitOfWork) : IRequestHandler<DeleteBrandCommand, GenericResponse<string>>
    {
        public async Task<GenericResponse<string>> Handle(DeleteBrandCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request != null && request.BrandId > 0)
                {
                    var findBrand = await _unitOfWork.brandRepository.GetByIdAsync(request.BrandId, cancellationToken);
                    if (findBrand != null)
                    {
                        await _unitOfWork.brandRepository.DeleteAsync(request.BrandId, cancellationToken);
                        await _unitOfWork.brandRepository.SaveAsync(cancellationToken);
                        return new GenericResponse<string> { Content = null, Error = null, Message = "Brand Deleted Successfully.", Success = true };
                    }
                    return new GenericResponse<string> { Content = null, Error = "Not Found", Message = $"No Record found with the given Brand Id {request.BrandId}", Success = false };
                }
                return new GenericResponse<string> { Content = null, Error = "Enter valid data", Message = "Please enter valid data", Success = false };
            }
            catch (Exception ex)
            {
                return new GenericResponse<string>
                {
                    Content = null,
                    Error = ex.Message,
                    Message = "An error occurred while deleting brand",
                    Success = false
                };
            }
        }
    }
}
