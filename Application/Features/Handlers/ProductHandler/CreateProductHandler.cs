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

                // Brand validation only mandatory for clothing
                if (productDto.IndustryType == IndustryType.ClothingFashion && (!productDto.BrandId.HasValue || productDto.BrandId <= 0))
                {
                    return new GenericResponse<ProductDto>
                    {
                        Content = null,
                        Error = "Validation Error",
                        Message = "A valid brand must be selected for clothing products.",
                        Success = false
                    };
                }

                // 2. Load Master Sizes to Validate Submitted Size IDs
                var allMasterSizes = (await _unitOfWork.sizeRepository.GetAllAsync(cancellationToken)).ToList();
                var sizeLookup = allMasterSizes.ToDictionary(s => s.SizeId, s => s.SizeName);

                // 3. Variant Validation
                if (productDto.ProductVariants != null && productDto.ProductVariants.Count > 0)
                {
                    foreach (var variant in productDto.ProductVariants)
                    {
                        if (productDto.IndustryType == IndustryType.ClothingFashion && (!variant.ColorId.HasValue || variant.ColorId <= 0))
                        {
                            return new GenericResponse<ProductDto>
                            {
                                Content = null,
                                Error = "Validation Error",
                                Message = "Please select a valid color for each clothing product variant.",
                                Success = false
                            };
                        }

                        if (variant.Price < 0 || variant.SalePrice < 0 || variant.CostPrice < 0)
                        {
                            return new GenericResponse<ProductDto>
                            {
                                Content = null,
                                Error = "Validation Error",
                                Message = "Price, sale price, and cost price cannot be negative.",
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

                        // Enforce mandatory CostPrice input for every SKU variant
                        if (variant.CostPrice <= 0 && productDto.CostPrice > 0)
                        {
                            variant.CostPrice = productDto.CostPrice;
                        }
                        else if (variant.CostPrice <= 0)
                        {
                            return new GenericResponse<ProductDto>
                            {
                                Content = null,
                                Error = "Validation Error",
                                Message = $"Cost price for variant '{variant.VariantSKU ?? "Default"}' is mandatory and must be greater than zero for accurate COGS tracking.",
                                Success = false
                            };
                        }
                    }
                }

                // 4. Multi-Tenant Isolation & Role-Based Store Ownership Enforcement
                var isSuperAdmin = _tenantContext?.IsSuperAdminRequest ?? false;
                var currentTenantId = _tenantContext?.CurrentTenantId ?? 1;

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
                product.IndustryType = productDto.IndustryType;
                product.BasePrice = productDto.BasePrice;
                product.CostPrice = productDto.CostPrice;
                product.TaxPercentage = productDto.TaxPercentage;
                product.IsActive = productDto.IsActive;
                product.IndustryAttributesJson = productDto.IndustryAttributesJson;

                if (product.IndustryType == IndustryType.ClothingFashion)
                {
                    product.FitId = product.FitId.GetValueOrDefault() > 0 ? product.FitId : 1;
                    product.FabricId = product.FabricId.GetValueOrDefault() > 0 ? product.FabricId : 1;
                    product.SleeveId = product.SleeveId.GetValueOrDefault() > 0 ? product.SleeveId : 1;
                    product.NeckTypeId = product.NeckTypeId.GetValueOrDefault() > 0 ? product.NeckTypeId : 1;
                    product.FabricCareId = product.FabricCareId.GetValueOrDefault() > 0 ? product.FabricCareId : 1;
                }
                else
                {
                    product.FitId = productDto.FitId > 0 ? productDto.FitId : null;
                    product.FabricId = productDto.FabricId > 0 ? productDto.FabricId : null;
                    product.SleeveId = productDto.SleeveId > 0 ? productDto.SleeveId : null;
                    product.NeckTypeId = productDto.NeckTypeId > 0 ? productDto.NeckTypeId : null;
                    product.FabricCareId = productDto.FabricCareId > 0 ? productDto.FabricCareId : null;
                    product.BrandId = productDto.BrandId > 0 ? productDto.BrandId : null;
                }

                // 6. Process Product Variants, Images & Clean Size Relationships
                if (product.ProductVariants != null)
                {
                    var variantDtoList = productDto.ProductVariants?.ToList() ?? new List<ProductVariantDto>();
                    int vIndex = 0;

                    foreach (var variant in product.ProductVariants)
                    {
                        var vDto = variantDtoList.ElementAtOrDefault(vIndex);

                        variant.ProductVariantId = 0;
                        variant.ProductId = 0;
                        variant.Product = product;
                        if (vDto != null)
                        {
                            variant.CostPrice = vDto.CostPrice;
                            variant.VariantSKU = string.IsNullOrWhiteSpace(vDto.VariantSKU) ? $"{product.SKU}-{vIndex + 1}" : vDto.VariantSKU;
                            variant.VariantName = vDto.VariantName;
                            variant.BarCode = vDto.BarCode;
                            variant.VariantAttributesJson = vDto.VariantAttributesJson;
                        }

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

                        // Attach deduplicated ProductVariantSizes with null Size navigation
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
                            Size = null!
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

                        // Record initial StockIn for any variants with initial inventory > 0
                        if (product.ProductVariants != null && product.ProductVariants.Count > 0)
                        {
                            foreach (var variant in product.ProductVariants)
                            {
                                if (variant.Inventory > 0)
                                {
                                    var initialTx = new InventoryTransaction
                                    {
                                        TenantId = resolvedTenantId,
                                        ProductVariantId = variant.ProductVariantId,
                                        TransactionType = InventoryTransactionType.StockIn,
                                        QuantityDelta = variant.Inventory,
                                        ResultingStock = variant.Inventory,
                                        UnitCostPrice = variant.CostPrice > 0 ? variant.CostPrice : product.CostPrice,
                                        ReferenceNumber = $"INIT-{product.SKU}-{variant.ProductVariantId}",
                                        Notes = "Initial stock-in upon product creation",
                                        RecordedByUserId = null,
                                        CreatedAt = DateTime.UtcNow
                                    };
                                    await _dbContext.InventoryTransactions.AddAsync(initialTx, cancellationToken);
                                }
                            }
                            await _dbContext.SaveChangesAsync(cancellationToken);
                        }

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
