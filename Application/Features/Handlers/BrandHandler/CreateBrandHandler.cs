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
    public class CreateBrandHandler(IUnitOfWork _unitOfWork, IMapper mapper) 
        : IRequestHandler<CreateBrandCommand, GenericResponse<BrandDto>>
    {
        public async Task<GenericResponse<BrandDto>> Handle(CreateBrandCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request?.Brand != null)
                {
                    Brand brand = mapper.Map<Brand>(request.Brand);
                    if (brand != null)
                    {
                        await _unitOfWork.brandRepository.InsertAsync(brand);
                        await _unitOfWork.brandRepository.SaveAsync(cancellationToken);

                        var createdDto = mapper.Map<BrandDto>(brand);
                        return new GenericResponse<BrandDto> 
                        { 
                            Content = createdDto, 
                            Error = null, 
                            Message = "Brand Created Successfully", 
                            Success = true 
                        };
                    }
                    return new GenericResponse<BrandDto> { Content = null, Error = "Error occurred", Message = "Error occurred while saving the data", Success = false };
                }
                return new GenericResponse<BrandDto> { Content = null, Error = "Enter valid data", Message = "Please enter valid data", Success = false };
            }
            catch (Exception ex)
            {
                return new GenericResponse<BrandDto>
                {
                    Content = null,
                    Error = ex.Message,
                    Message = "An error occurred while creating brand",
                    Success = false
                };
            }
        }
    }
}
