using Application.Common.Interfaces;
using Application.DTO;
using Application.Features.Products.Commands;
using Application.Interfaces;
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
    public class UpdateProductHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IImageStorageService imageStorageService,
        ITenantContext? tenantContext = null) 
        : IRequestHandler<UpdateProductCommand, GenericResponse<string>>
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        private readonly IMapper _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        private readonly IImageStorageService _imageStorageService = imageStorageService ?? throw new ArgumentNullException(nameof(imageStorageService));
        private readonly ITenantContext? _tenantContext = tenantContext;

        public async Task<GenericResponse<string>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
        {
            if (request?.Product == null) 
                throw new ArgumentNullException(nameof(request.Product), "Product data cannot be null.");

            // 1. Verify existence and tenant ownership before applying any modifications
            var existingProduct = await _unitOfWork.productRepository.GetByIdAsync(request.Product.ProductId, cancellationToken);
            if (existingProduct == null)
            {
                return new GenericResponse<string>
                {
                    Message = $"Product #{request.Product.ProductId} not found or you do not have permission to modify it.",
                    Success = false,
                    Error = "Not Found or Forbidden"
                };
            }

            if (_tenantContext?.CurrentTenantId.HasValue == true &&
                !(_tenantContext.IsSuperAdminRequest) &&
                existingProduct.TenantId != _tenantContext.CurrentTenantId.Value)
            {
                return new GenericResponse<string>
                {
                    Message = "Forbidden: You do not have permission to modify products belonging to another store.",
                    Success = false,
                    Error = "Forbidden"
                };
            }

            if (request.Product.ProductVariants != null)
            {
                foreach (ProductVariantDto productVariant in request.Product.ProductVariants)
                {
                    if (productVariant.CostPrice <= 0)
                    {
                        return new GenericResponse<string>
                        {
                            Message = "Cost price is mandatory and must be greater than zero for all product variants.",
                            Success = false,
                            Error = "Validation Error"
                        };
                    }

                    if (productVariant.Image != null && productVariant.Image.Count > 0)
                    {
                        var uploadedImageUrls = new List<string>();

                        foreach (var image in productVariant.Image)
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

                        productVariant.Image = uploadedImageUrls;
                    }

                    if (productVariant.Price > 0 && productVariant.Discount >= 0)
                    {
                        decimal discountAmount = (productVariant.Price * productVariant.Discount) / 100;
                        decimal salePrice = productVariant.Price - discountAmount;
                        productVariant.SalePrice = salePrice;
                    }
                }
            }

            var product = _mapper.Map<Product>(request.Product) 
                ?? throw new InvalidOperationException("Mapping to Product entity failed.");

            // Guarantee tenant ID cannot be modified or hijacked
            product.TenantId = existingProduct.TenantId;

            await _unitOfWork.productVariantRepository.UpdateProductVariantAsync(product.ProductVariants, cancellationToken);
            await _unitOfWork.productVariantSize.UpdateProductVariantSizeAsync(
                product?.ProductVariants?
                    .SelectMany(x => x.ProductVariantSizes ?? new List<ProductVariantSize>())
                    .ToList() ?? new List<ProductVariantSize>(), 
                cancellationToken);

            await _unitOfWork.productRepository.UpdateAsync(product);
            await _unitOfWork.productRepository.SaveAsync(cancellationToken);

            return new GenericResponse<string>
            {
                Message = "Data Updated Successfully",
                Success = true
            };
        }
    }
}
