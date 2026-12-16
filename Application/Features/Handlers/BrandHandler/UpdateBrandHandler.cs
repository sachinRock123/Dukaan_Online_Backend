using Application.DTO;
using Application.Features.Brands.Commands;
using Application.Interfaces.IRepository;
using AutoMapper;
using Domain.Entities;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Handlers.BrandHandler
{
    public class UpdateBrandHandler(IUnitOfWork _unitOfWork, IMapper _mapper) 
        : IRequestHandler<UpdateBrandCommand, GenericResponse<string>>
    {
        public async Task<GenericResponse<string>> Handle(UpdateBrandCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request?.Brand != null && request.Brand.BrandId > 0)
                {
                    Brand findBrand = await _unitOfWork.brandRepository.GetByIdAsync(request.Brand.BrandId, cancellationToken);
                    if (findBrand != null)
                    {
                        _mapper.Map(request.Brand, findBrand);
                        await _unitOfWork.brandRepository.UpdateAsync(findBrand);
                        await _unitOfWork.brandRepository.SaveAsync(cancellationToken);
                        return new GenericResponse<string> { Content = "Updated Successfully", Error = null, Message = "Brand Updated Successfully", Success = true };
                    }
                    return new GenericResponse<string> { Content = null, Error = "Error while finding record", Message = $"No Record found with the given Brand Id {request.Brand.BrandId}", Success = false };
                }
                return new GenericResponse<string> { Content = null, Error = "Enter valid data", Message = "Please enter valid data", Success = false };
            }
            catch (Exception ex)
            {
                return new GenericResponse<string>
                {
                    Content = null,
                    Error = ex.Message,
                    Message = "An error occurred while updating brand",
                    Success = false
                };
            }
        }
    }
}
