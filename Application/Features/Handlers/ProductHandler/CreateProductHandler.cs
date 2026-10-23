using Application.Common.Interfaces;
using Application.DTO;
using Application.Features.Products.Commands;
using Application.Interfaces.IRepository;
using AutoMapper;
using Domain.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Handlers.ProductHandler
{
    public class CreateProductHandler : IRequestHandler<CreateProductCommand, GenericResponse<ProductDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IImageStorageService _imageStorageService;

        public CreateProductHandler(IUnitOfWork unitOfWork, IMapper mapper, IImageStorageService imageStorageService)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _imageStorageService = imageStorageService ?? throw new ArgumentNullException(nameof(imageStorageService));
        }

        public async Task<GenericResponse<ProductDto>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request?.Product == null)
                    throw new ArgumentNullException(nameof(request.Product), "Product data cannot be null.");

                // Map the ProductDto to Product entity
                Product product = _mapper.Map<Product>(request.Product);

                // Process images for each product variant
                if (product.ProductVariants != null)
                {
                    foreach (var variant in product.ProductVariants)
                    {
                        if (variant.Image != null && variant.Image.Count > 0)
                        {
                            var uploadedImageUrls = new List<string>();

                            foreach (var image in variant.Image)
                            {
                                if (!string.IsNullOrWhiteSpace(image))
                                {
                                    if (!image.StartsWith("http"))
                                    {
                                        string fileName = $"{Guid.NewGuid()}.jpg";
                                        byte[] imageByteArray = Convert.FromBase64String(image);
                                        var imageUrl = await _imageStorageService.UploadImageAsync(imageByteArray, fileName, cancellationToken);
                                        if (imageUrl == null)
                                        {
                                            throw new InvalidOperationException("Error while processing the image.");
                                        }
                                        uploadedImageUrls.Add(imageUrl);
                                    }
                                    else
                                    {
                                        uploadedImageUrls.Add(image);
                                    }
                                }
                            }

                            variant.Image = uploadedImageUrls;
                        }
                    }
                }

                // Save Product
                await _unitOfWork.productRepository.InsertAsync(product);
                await _unitOfWork.productRepository.SaveAsync(cancellationToken);

                var responseData = _mapper.Map<ProductDto>(product);

                return new GenericResponse<ProductDto>
                {
                    Content = responseData,
                    Message = "Product and variants created successfully",
                    Success = true
                };
            }
            catch (Exception ex)
            {
                return new GenericResponse<ProductDto>
                {
                    Content = null,
                    Error = ex.Message,
                    Message = "An error occurred while processing your request.",
                    Success = false
                };
            }
        }
    }
}
