using Application.Common.Interfaces;
using Application.DTO;
using Application.Features.Handlers.ProductHandler;
using Application.Features.Products.Commands;
using Application.Interfaces;
using Application.Interfaces.IRepository;
using Application.Mappings;
using AutoMapper;
using Domain.Entities;
using FluentAssertions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class ProductCreationUnitTests
    {
        private readonly IMapper _mapper;
        private readonly List<Size> _masterSizes;

        public ProductCreationUnitTests()
        {
            var config = new MapperConfiguration(cfg =>
            {
                cfg.AddProfile<MappingProfile>();
            });
            _mapper = config.CreateMapper();

            _masterSizes = new List<Size>
            {
                new Size { SizeId = 1, SizeName = "XS" },
                new Size { SizeId = 2, SizeName = "S" },
                new Size { SizeId = 3, SizeName = "M" },
                new Size { SizeId = 4, SizeName = "L" },
                new Size { SizeId = 5, SizeName = "XL" },
                new Size { SizeId = 6, SizeName = "XXL" }
            };
        }

        [Fact]
        public void MappingProfile_ProductVariantSizeDto_To_Entity_Should_Ignore_Size_Navigation()
        {
            var dto = new ProductVariantSizeDto
            {
                ProductVariantId = 10,
                SizeId = 3,
                Size = new SizeDto { SizeId = 3, SizeName = "M" }
            };

            var entity = _mapper.Map<ProductVariantSize>(dto);

            entity.Should().NotBeNull();
            entity.SizeId.Should().Be(3);
            entity.ProductVariantId.Should().Be(10);
            entity.Size.Should().BeNull("AutoMapper must ignore Size navigation so detached instances are not added to EF change tracker.");
        }

        [Fact]
        public async Task CreateProduct_WithValidExistingSizes_ShouldSucceed_And_Not_Duplicate_Sizes()
        {
            var fakeUow = new FakeUnitOfWork(_masterSizes);
            var fakeImageStorage = new FakeImageStorageService();
            var fakeTenantContext = new FakeTenantContext(tenantId: 4, isSuperAdmin: false);

            var handler = new CreateProductHandler(fakeUow, _mapper, fakeImageStorage, fakeTenantContext);

            var command = new CreateProductCommand(new ProductDto
            {
                Name = "Cotton Crewneck T-Shirt",
                SKU = "TSH-COT-001",
                CategoryId = 1,
                BrandId = 2,
                Description = "High quality 100% combed cotton.",
                TenantId = 999, // Attempt to spoof tenant ID
                ProductVariants = new List<ProductVariantDto>
                {
                    new ProductVariantDto
                    {
                        ColorId = 1,
                        Price = 799m,
                        SalePrice = 599m,
                        CostPrice = 350m,
                        Discount = 25,
                        Inventory = 50,
                        ProductVariantSizes = new List<ProductVariantSizeDto>
                        {
                            new ProductVariantSizeDto { SizeId = 1, Size = new SizeDto { SizeId = 1, SizeName = "XS" } },
                            new ProductVariantSizeDto { SizeId = 2, Size = new SizeDto { SizeId = 2, SizeName = "S" } }
                        }
                    }
                }
            });

            var result = await handler.Handle(command, CancellationToken.None);

            result.Success.Should().BeTrue();
            result.Content.Should().NotBeNull();

            // Verify tenant boundary enforcement
            fakeUow.InsertedProducts.Should().HaveCount(1);
            var inserted = fakeUow.InsertedProducts[0];
            inserted.TenantId.Should().Be(4, "Seller must be restricted to their active tenant context and cannot spoof TenantId.");

            // Verify variant sizes
            inserted.ProductVariants.Should().HaveCount(1);
            var variant = inserted.ProductVariants.First();
            variant.ProductVariantSizes.Should().HaveCount(2);

            foreach (var pvs in variant.ProductVariantSizes)
            {
                pvs.Size.Should().BeNull("Master size entity navigation must be null so EF Core does not perform explicit IDENTITY_INSERT.");
                _masterSizes.Select(s => s.SizeId).Should().Contain(pvs.SizeId);
            }
        }

        [Fact]
        public async Task CreateProduct_WithInvalidSizeId_ShouldReturnValidationError()
        {
            var fakeUow = new FakeUnitOfWork(_masterSizes);
            var fakeImageStorage = new FakeImageStorageService();
            var fakeTenantContext = new FakeTenantContext(tenantId: 1, isSuperAdmin: false);

            var handler = new CreateProductHandler(fakeUow, _mapper, fakeImageStorage, fakeTenantContext);

            var command = new CreateProductCommand(new ProductDto
            {
                Name = "Linen Summer Shirt",
                SKU = "SHR-LIN-002",
                CategoryId = 1,
                BrandId = 1,
                Description = "Lightweight breathable linen.",
                ProductVariants = new List<ProductVariantDto>
                {
                    new ProductVariantDto
                    {
                        ColorId = 2,
                        Price = 1200m,
                        SalePrice = 999m,
                        CostPrice = 500m,
                        Inventory = 20,
                        ProductVariantSizes = new List<ProductVariantSizeDto>
                        {
                            new ProductVariantSizeDto { SizeId = 999 } // Invalid Size ID
                        }
                    }
                }
            });

            var result = await handler.Handle(command, CancellationToken.None);

            result.Success.Should().BeFalse();
            result.Error.Should().Be("Invalid Size");
            result.Message.Should().Contain("999");
            fakeUow.InsertedProducts.Should().BeEmpty();
        }

        [Fact]
        public async Task CreateProduct_WithDuplicateSizes_ShouldDeduplicateSizesPerVariant()
        {
            var fakeUow = new FakeUnitOfWork(_masterSizes);
            var fakeImageStorage = new FakeImageStorageService();
            var fakeTenantContext = new FakeTenantContext(tenantId: 1, isSuperAdmin: false);

            var handler = new CreateProductHandler(fakeUow, _mapper, fakeImageStorage, fakeTenantContext);

            var command = new CreateProductCommand(new ProductDto
            {
                Name = "Denim Jacket",
                SKU = "JKT-DNM-003",
                CategoryId = 2,
                BrandId = 1,
                Description = "Rugged denim outer layer.",
                ProductVariants = new List<ProductVariantDto>
                {
                    new ProductVariantDto
                    {
                        ColorId = 3,
                        Price = 2500m,
                        SalePrice = 2000m,
                        CostPrice = 1100m,
                        Inventory = 15,
                        ProductVariantSizes = new List<ProductVariantSizeDto>
                        {
                            new ProductVariantSizeDto { SizeId = 3 },
                            new ProductVariantSizeDto { SizeId = 3 }, // Duplicate
                            new ProductVariantSizeDto { SizeId = 4 }
                        }
                    }
                }
            });

            var result = await handler.Handle(command, CancellationToken.None);

            result.Success.Should().BeTrue();
            var insertedVariant = fakeUow.InsertedProducts[0].ProductVariants.First();
            insertedVariant.ProductVariantSizes.Should().HaveCount(2, "Duplicate size selections within a variant must be deduplicated.");
            insertedVariant.ProductVariantSizes.Select(s => s.SizeId).Should().Equal(new[] { 3, 4 });
        }

        [Fact]
        public async Task CreateProduct_WithSalePriceGreaterThanRegularPrice_ShouldFailValidation()
        {
            var fakeUow = new FakeUnitOfWork(_masterSizes);
            var fakeImageStorage = new FakeImageStorageService();
            var fakeTenantContext = new FakeTenantContext(tenantId: 1, isSuperAdmin: false);

            var handler = new CreateProductHandler(fakeUow, _mapper, fakeImageStorage, fakeTenantContext);

            var command = new CreateProductCommand(new ProductDto
            {
                Name = "Silk Scarf",
                SKU = "SCF-SLK-004",
                CategoryId = 4,
                BrandId = 2,
                Description = "Pure mulberry silk.",
                ProductVariants = new List<ProductVariantDto>
                {
                    new ProductVariantDto
                    {
                        ColorId = 1,
                        Price = 500m,
                        SalePrice = 650m, // Invalid: sale price > regular price
                        CostPrice = 250m,
                        Inventory = 10
                    }
                }
            });

            var result = await handler.Handle(command, CancellationToken.None);

            result.Success.Should().BeFalse();
            result.Error.Should().Be("Validation Error");
            result.Message.Should().Contain("cannot exceed");
            fakeUow.InsertedProducts.Should().BeEmpty();
        }

        [Fact]
        public async Task CreateProduct_MultipleVariantsAndSizes_ShouldPersistAllCorrectly()
        {
            var fakeUow = new FakeUnitOfWork(_masterSizes);
            var fakeImageStorage = new FakeImageStorageService();
            var fakeTenantContext = new FakeTenantContext(tenantId: 1, isSuperAdmin: false);

            var handler = new CreateProductHandler(fakeUow, _mapper, fakeImageStorage, fakeTenantContext);

            var command = new CreateProductCommand(new ProductDto
            {
                Name = "Oxford Casual Shirt",
                SKU = "SHR-OXF-005",
                CategoryId = 1,
                BrandId = 1,
                Description = "Everyday smart casual button-down shirt.",
                ProductVariants = new List<ProductVariantDto>
                {
                    new ProductVariantDto
                    {
                        ColorId = 1,
                        Price = 1499m,
                        SalePrice = 1199m,
                        CostPrice = 700m,
                        Inventory = 30,
                        ProductVariantSizes = new List<ProductVariantSizeDto>
                        {
                            new ProductVariantSizeDto { SizeId = 2 },
                            new ProductVariantSizeDto { SizeId = 3 }
                        }
                    },
                    new ProductVariantDto
                    {
                        ColorId = 2,
                        Price = 1499m,
                        SalePrice = 1199m,
                        CostPrice = 700m,
                        Inventory = 25,
                        ProductVariantSizes = new List<ProductVariantSizeDto>
                        {
                            new ProductVariantSizeDto { SizeId = 3 },
                            new ProductVariantSizeDto { SizeId = 4 },
                            new ProductVariantSizeDto { SizeId = 5 }
                        }
                    }
                }
            });

            var result = await handler.Handle(command, CancellationToken.None);

            result.Success.Should().BeTrue();
            var product = fakeUow.InsertedProducts[0];
            product.ProductVariants.Should().HaveCount(2);

            var v1 = product.ProductVariants.ElementAt(0);
            v1.ProductVariantSizes.Should().HaveCount(2);

            var v2 = product.ProductVariants.ElementAt(1);
            v2.ProductVariantSizes.Should().HaveCount(3);
        }

        // --- Test Doubles ---
        private class FakeTenantContext : ITenantContext
        {
            public int? CurrentTenantId { get; set; }
            public string? CurrentTenantSlug => "store";
            public Tenant? CurrentTenant { get; set; }
            public bool IsSuperAdminRequest { get; set; }

            public FakeTenantContext(int? tenantId, bool isSuperAdmin)
            {
                CurrentTenantId = tenantId;
                IsSuperAdminRequest = isSuperAdmin;
            }

            public void SetTenant(Tenant tenant)
            {
                CurrentTenant = tenant;
                CurrentTenantId = tenant.TenantId;
            }

            public void SetSuperAdminMode(bool isSuperAdmin)
            {
                IsSuperAdminRequest = isSuperAdmin;
            }
        }

        private class FakeImageStorageService : IImageStorageService
        {
            public Task<string?> UploadImageAsync(byte[] imageBytes, string fileName, CancellationToken cancellationToken = default)
            {
                return Task.FromResult<string?>($"https://cdn.example.com/{fileName}");
            }
        }

        private class FakeUnitOfWork : IUnitOfWork
        {
            public List<Product> InsertedProducts { get; } = new();
            private readonly List<Size> _sizes;

            public FakeUnitOfWork(List<Size> sizes)
            {
                _sizes = sizes;
                sizeRepository = new FakeSizeRepository(_sizes);
                productRepository = new FakeProductRepository(InsertedProducts);
            }

            public IBrandRepository brandRepository => throw new NotImplementedException();
            public ICategoryRepository categoryRepository => throw new NotImplementedException();
            public ICustomerRepository customerRepository => throw new NotImplementedException();
            public IProductRepository productRepository { get; }
            public IProductVariantRepository productVariantRepository => throw new NotImplementedException();
            public IFitRepository fitRepository => throw new NotImplementedException();
            public IFabricRepository fabricRepository => throw new NotImplementedException();
            public IFabricCareRepository fabricCareRepository => throw new NotImplementedException();
            public ISleeveRepository sleeveRepository => throw new NotImplementedException();
            public INeckTypeRepository neckTypeRepository => throw new NotImplementedException();
            public IColorRepository colorRepository => throw new NotImplementedException();
            public ISizeRepository sizeRepository { get; }
            public IProductVariantSize productVariantSize => throw new NotImplementedException();
            public ICartRepository cartRepository => throw new NotImplementedException();
            public IEmailOtpRepository emailOtpRepository => throw new NotImplementedException();
        }

        private class FakeSizeRepository : ISizeRepository
        {
            private readonly List<Size> _sizes;
            public FakeSizeRepository(List<Size> sizes) => _sizes = sizes;

            public Task<IEnumerable<Size>> GetAllAsync(CancellationToken cancellationToken) =>
                Task.FromResult<IEnumerable<Size>>(_sizes);

            public Task<Size> GetByIdAsync(object id, CancellationToken cancellationToken) =>
                Task.FromResult(_sizes.FirstOrDefault(s => s.SizeId == (int)id)!);

            public Task InsertAsync(Size obj) => Task.CompletedTask;
            public Task UpdateAsync(Size obj) => Task.CompletedTask;
            public Task DeleteAsync(object id, CancellationToken cancellationToken) => Task.CompletedTask;
            public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }

        private class FakeProductRepository : IProductRepository
        {
            private readonly List<Product> _inserted;
            public FakeProductRepository(List<Product> inserted) => _inserted = inserted;

            public Task InsertAsync(Product obj)
            {
                _inserted.Add(obj);
                return Task.CompletedTask;
            }

            public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task<IEnumerable<Product>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Product>>(_inserted);
            public Task<Product> GetByIdAsync(object id, CancellationToken cancellationToken) => Task.FromResult(_inserted.FirstOrDefault(p => p.ProductId == (int)id)!);
            public Task UpdateAsync(Product obj) => Task.CompletedTask;
            public Task DeleteAsync(object id, CancellationToken cancellationToken) => Task.CompletedTask;
            public Task<IEnumerable<Product>> GetAllWithVariantsAndSizesAsync(CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Product>>(_inserted);
            public Task<IEnumerable<Product>> SearchWithVariantsAndSizesAsync(string searchTerm, CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Product>>(_inserted);
            public Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedWithVariantsAndSizesAsync(string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken) => Task.FromResult((Items: (IEnumerable<Product>)_inserted, TotalCount: _inserted.Count));
        }
    }
}
