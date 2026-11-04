using Application.Common.Interfaces;
using Application.DTO;
using Application.Features.Products.Commands;
using Application.Interfaces;
using Application.Interfaces.IRepository;
using AutoMapper;
using Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;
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
        private readonly ITenantContext? _tenantContext;
        private readonly IApplicationDbcontext? _dbContext;
        private readonly ILogger<CreateProductHandler>? _logger;

        public CreateProductHandler(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IImageStorageService imageStorageService,
            ITenantContext? tenantContext = null,
            IApplicationDbcontext? dbContext = null,
            ILogger<CreateProductHandler>? logger = null)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _imageStorageService = imageStorageService ?? throw new ArgumentNullException(nameof(imageStorageService));
            _tenantContext = tenantContext;
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<GenericResponse<ProductDto>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request?.Product == null)
                {
                    return new GenericResponse<ProductDto>
                    {
                        Content = null,
                        Error = "Validation Error",
                        Message = "Product data cannot be null.",
                        Success = false
                    };
                }

                var productDto = request.Product;

                // 1. Core Field Validations
                if (string.IsNullOrWhiteSpace(productDto.Name))
                {
                    return new GenericResponse<ProductDto>
                    {
                        Content = null,
                        Error = "Validation Error",
                        Message = "Product name is required.",
                        Success = false
                    };
                }

                if (string.IsNullOrWhiteSpace(productDto.SKU))
                {
                    return new GenericResponse<ProductDto>
                    {
                        Content = null,
                        Error = "Validation Error",
                        Message = "Product SKU is required.",
                        Success = false
                    };
                }

                if (productDto.CategoryId <= 0)
                {
                    return new GenericResponse<ProductDto>
                    {
                        Content = null,
                        Error = "Validation Error",
                        Message = "A valid category must be selected.",
                        Success = false
                    };
                }

                if (productDto.BrandId <= 0)
                {
                    return new GenericResponse<ProductDto>
                    {
                        Content = null,
                        Error = "Validation Error",
                        Message = "A valid brand must be selected.",
                        Success = false
                    };
                }

                // 2. Load Master Sizes to Validate Submitted Size IDs
                var allMasterSizes = (await _unitOfWork.sizeRepository.GetAllAsync(cancellationToken)).ToList();
                var sizeLookup = allMasterSizes.ToDictionary(s => s.SizeId, s => s.SizeName);

                // 3. Variant & Size Validation
                if (productDto.ProductVariants != null && productDto.ProductVariants.Count > 0)
                {
                    foreach (var variant in productDto.ProductVariants)
                    {
                        if (variant.ColorId <= 0)
                        {
                            return new GenericResponse<ProductDto>
                            {
                                Content = null,
                                Error = "Validation Error",
                                Message = "Please select a valid color for each product variant.",
                                Success = false
                            };
                        }

                        if (variant.Price < 0 || variant.SalePrice < 0)
                        {
                            return new GenericResponse<ProductDto>
                            {
                                Content = null,
                                Error = "Validation Error",
                                Message = "Price and sale price cannot be negative.",
                                Success = false
                            };
                        }

                        if (variant.SalePrice > 0 && variant.Price > 0 && variant.SalePrice > variant.Price)
                        {
                            return new GenericResponse<ProductDto>
                            {
                                Content = null,
                                Error = "Validation Error",
                                Message = $"Sale price ({variant.SalePrice}) cannot exceed original price ({variant.Price}).",
                                Success = false
                            };
                        }

                        if (variant.Inventory < 0)
                        {
                            return new GenericResponse<ProductDto>
                            {
                                Content = null,
                                Error = "Validation Error",
                                Message = "Inventory quantity cannot be negative.",
                                Success = false
                            };
                        }

                        if (variant.ProductVariantSizes != null)
                        {
                            foreach (var vs in variant.ProductVariantSizes)
                            {
                                var sizeId = vs.SizeId > 0 ? vs.SizeId : vs.Size?.SizeId ?? 0;
                                if (sizeId <= 0 || !sizeLookup.ContainsKey(sizeId))
                                {
                                    return new GenericResponse<ProductDto>
                                    {
                                        Content = null,
                                        Error = "Invalid Size",
                                        Message = $"Size with ID {sizeId} is invalid or does not exist in the master catalogue.",
                                        Success = false
                                    };
                                }
                            }
                        }
                    }
                }

                // 4. Multi-Tenant Isolation & Role-Based Store Ownership Enforcement
                var isSuperAdmin = _tenantContext?.IsSuperAdminRequest ?? false;
                var currentTenantId = _tenantContext?.CurrentTenantId ?? 1;

                // Non-superadmin sellers and store-admins are strictly bound to their active store tenant
                int resolvedTenantId = isSuperAdmin && productDto.TenantId > 0
                    ? productDto.TenantId
                    : currentTenantId;

                productDto.TenantId = resolvedTenantId;

                // 5. Map ProductDto to Product Entity
                Product product = _mapper.Map<Product>(productDto);
                product.ProductId = 0;
                product.TenantId = resolvedTenantId;
                product.ListedOn = product.ListedOn == default ? DateTime.UtcNow : product.ListedOn;
                product.ListedBy = string.IsNullOrWhiteSpace(product.ListedBy) ? "Seller" : product.ListedBy;
                product.FitId = product.FitId > 0 ? product.FitId : 1;
                product.FabricId = product.FabricId > 0 ? product.FabricId : 1;
                product.SleeveId = product.SleeveId > 0 ? product.SleeveId : 1;
                product.NeckTypeId = product.NeckTypeId > 0 ? product.NeckTypeId : 1;
                product.FabricCareId = product.FabricCareId > 0 ? product.FabricCareId : 1;

                // 6. Process Product Variants, Images & Clean Size Relationships
                if (product.ProductVariants != null)
                {
                    var variantDtoList = productDto.ProductVariants?.ToList() ?? new List<ProductVariantDto>();
                    int vIndex = 0;

                    foreach (var variant in product.ProductVariants)
                    {
                        variant.ProductVariantId = 0;
                        variant.ProductId = 0;
                        variant.Product = product;

                        // Process variant images
                        if (variant.Image != null && variant.Image.Count > 0)
                        {
                            var uploadedImageUrls = new List<string>();
                            foreach (var image in variant.Image)
                            {
                                if (!string.IsNullOrWhiteSpace(image))
                                {
                                    if (!image.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                                    {
                                        string fileName = $"{Guid.NewGuid()}.jpg";
                                        byte[] imageByteArray = Convert.FromBase64String(image);
                                        var imageUrl = await _imageStorageService.UploadImageAsync(imageByteArray, fileName, cancellationToken);
                                        if (imageUrl == null)
                                        {
                                            throw new InvalidOperationException("Error while processing variant image.");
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

                        // Attach deduplicated ProductVariantSizes with null Size navigation to avoid IDENTITY_INSERT error
                        var vDto = variantDtoList.ElementAtOrDefault(vIndex);
                        var distinctSizeIds = vDto?.ProductVariantSizes != null
                            ? vDto.ProductVariantSizes
                                .Select(s => s.SizeId > 0 ? s.SizeId : s.Size?.SizeId ?? 0)
                                .Where(id => id > 0 && sizeLookup.ContainsKey(id))
                                .Distinct()
                                .ToList()
                            : new List<int>();

                        variant.ProductVariantSizes = distinctSizeIds.Select(sizeId => new ProductVariantSize
                        {
                            ProductVariantId = 0,
                            ProductVariant = variant,
                            SizeId = sizeId,
                            Size = null! // Only foreign key SizeId is set; do NOT attach detached Size master entity
                        }).ToList();

                        vIndex++;
                    }
                }

                // 7. Atomic Database Persistence with Transaction Rollback Protection
                if (_dbContext != null)
                {
                    using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);
                    try
                    {
                        await _unitOfWork.productRepository.InsertAsync(product);
                        await _unitOfWork.productRepository.SaveAsync(cancellationToken);
                        await transaction.CommitAsync(cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        _logger?.LogError(ex, "Transaction rollback during product creation for SKU {SKU}", product.SKU);
                        throw;
                    }
                }
                else
                {
                    await _unitOfWork.productRepository.InsertAsync(product);
                    await _unitOfWork.productRepository.SaveAsync(cancellationToken);
                }

                // 8. Map to Response DTO & Populate Master Size Names for API Consumer
                var responseData = _mapper.Map<ProductDto>(product);
                if (responseData.ProductVariants != null)
                {
                    foreach (var v in responseData.ProductVariants)
                    {
                        if (v.ProductVariantSizes != null)
                        {
                            foreach (var pvs in v.ProductVariantSizes)
                            {
                                if (pvs.Size == null && sizeLookup.TryGetValue(pvs.SizeId, out var sName))
                                {
                                    pvs.Size = new SizeDto
                                    {
                                        SizeId = pvs.SizeId,
                                        SizeName = sName
                                    };
                                }
                            }
                        }
                    }
                }

                return new GenericResponse<ProductDto>
                {
                    Content = responseData,
                    Message = "Product and variants created successfully",
                    Success = true
                };
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error creating product: {Message}", ex.Message);
                return new GenericResponse<ProductDto>
                {
                    Content = null,
                    Error = "Database Error",
                    Message = ex.InnerException?.Message ?? ex.Message,
                    Success = false
                };
            }
        }
    }
}
