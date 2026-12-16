using Application.Common.Interfaces;
using Application.DTO;
using Application.Features.Handlers.ProductHandler;
using Application.Features.Inventory.Commands;
using Application.Features.Inventory.DTOs;
using Application.Features.Inventory.Queries;
using Application.Features.Orders.Commands;
using Application.Features.Orders.DTOs;
using Application.Features.Products.Commands;
using Application.Interfaces;
using Application.Interfaces.IEmailService;
using Application.Interfaces.IRepository;
using Application.Mappings;
using AutoMapper;
using Domain.Entities;
using FluentAssertions;
using InfraStructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase6InventoryLedgerTests
    {
        private class TestTenantContext : ITenantContext
        {
            public int? CurrentTenantId { get; set; } = 1;
            public string? CurrentTenantSlug => "default";
            public Tenant? CurrentTenant { get; set; }
            public bool IsSuperAdminRequest { get; set; } = true;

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

        private class FakeEmailService : IEmailService
        {
            public Task SendResetPasswordEmail(string toEmail, string resetLink) => Task.CompletedTask;
            public Task SendOrderConfirmationEmail(string toEmail, string customerName, int orderId, decimal total, string? deliveryAddress, List<OrderItemEmailDto> items) => Task.CompletedTask;
            public Task SendOrderDispatchedEmail(string toEmail, string customerName, int orderId, string courier, string trackingNumber, string? deliveryAddress) => Task.CompletedTask;
            public Task SendOrderCancelledEmail(string toEmail, string customerName, int orderId, decimal refundAmount, string? reason) => Task.CompletedTask;
            public Task SendLowStockAlertEmail(string toEmail, string storeName, List<LowStockAlertItemDto> lowStockItems) => Task.CompletedTask;
            public Task SendReturnRequestedEmail(string toEmail, string customerName, int orderId, int returnRequestId, string reason, decimal amount) => Task.CompletedTask;
            public Task SendReturnStatusUpdatedEmail(string toEmail, string customerName, int orderId, int returnRequestId, string newStatus, string? note, decimal refundAmount) => Task.CompletedTask;
        }

        private class FakeUnitOfWork : IUnitOfWork
        {
            private readonly List<Size> _sizes;

            public FakeUnitOfWork(List<Size> sizes, ApplicationDbContext db)
            {
                _sizes = sizes;
                sizeRepository = new FakeSizeRepository(_sizes);
                productRepository = new FakeProductRepository(db);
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

            public void Dispose() { }
            public Task<int> SaveAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        }

        private class FakeSizeRepository(List<Size> sizes) : ISizeRepository
        {
            public Task<IEnumerable<Size>> GetAllAsync(CancellationToken cancellationToken) =>
                Task.FromResult<IEnumerable<Size>>(sizes);
            public Task<Size> GetByIdAsync(object id, CancellationToken cancellationToken) =>
                Task.FromResult(sizes.FirstOrDefault(s => s.SizeId == (int)id)!);
            public Task InsertAsync(Size obj) => Task.CompletedTask;
            public Task UpdateAsync(Size obj) => Task.CompletedTask;
            public Task DeleteAsync(object id, CancellationToken cancellationToken) => Task.CompletedTask;
            public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }

        private class FakeProductRepository(ApplicationDbContext db) : IProductRepository
        {
            public async Task InsertAsync(Product obj) => await db.Product.AddAsync(obj);
            public async Task SaveAsync(CancellationToken cancellationToken) => await db.SaveChangesAsync(cancellationToken);
            public Task<IEnumerable<Product>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Product>>(db.Product.ToList());
            public Task<Product> GetByIdAsync(object id, CancellationToken cancellationToken) => Task.FromResult(db.Product.Find(new object[] { (int)id })!);
            public Task UpdateAsync(Product obj) => Task.CompletedTask;
            public Task DeleteAsync(object id, CancellationToken cancellationToken) => Task.CompletedTask;
            public Task<IEnumerable<Product>> GetAllWithVariantsAndSizesAsync(CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Product>>(db.Product.ToList());
            public Task<IEnumerable<Product>> SearchWithVariantsAndSizesAsync(string term, CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Product>>(db.Product.ToList());
            public Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedWithVariantsAndSizesAsync(string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken) => Task.FromResult((Items: (IEnumerable<Product>)db.Product.ToList(), TotalCount: db.Product.Count()));
        }

        private (IServiceProvider, IMapper) CreateTestContext()
        {
            var services = new ServiceCollection();
            var dbName = Guid.NewGuid().ToString();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(dbName)
                       .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));

            services.AddScoped<IApplicationDbcontext>(sp => sp.GetRequiredService<ApplicationDbContext>());
            var tenantCtx = new TestTenantContext();
            services.AddScoped<ITenantContext>(_ => tenantCtx);

            var mapperConfig = new MapperConfiguration(cfg =>
            {
                cfg.AddProfile<MappingProfile>();
            });
            var mapper = mapperConfig.CreateMapper();
            services.AddSingleton(mapper);

            return (services.BuildServiceProvider(), mapper);
        }

        [Fact]
        public async Task CreateProduct_Rejects_Variant_With_Zero_Or_Negative_CostPrice()
        {
            var (sp, mapper) = CreateTestContext();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantCtx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

            var sizes = new List<Size> { new Size { SizeId = 1, SizeName = "M" } };
            var uow = new FakeUnitOfWork(sizes, db);
            var fakeImage = new FakeImageStorageService();
            var handler = new CreateProductHandler(uow, mapper, fakeImage, tenantCtx, db);

            var req = new CreateProductCommand(new ProductDto
            {
                Name = "Zero COGS Item",
                SKU = "ZERO-COGS-01",
                CategoryId = 1,
                IndustryType = IndustryType.KiranaGrocery,
                BasePrice = 100m,
                CostPrice = 0m,
                ProductVariants = new List<ProductVariantDto>
                {
                    new ProductVariantDto
                    {
                        Price = 100m,
                        SalePrice = 90m,
                        CostPrice = 0m, // Zero cost price
                        Inventory = 10
                    }
                }
            });

            var result = await handler.Handle(req, CancellationToken.None);

            result.Success.Should().BeFalse();
            result.Message.Should().Contain("Cost price");
            result.Message.Should().Contain("mandatory and must be greater than zero");
        }

        [Fact]
        public async Task CreateProduct_Records_Initial_StockIn_Transaction_In_Ledger()
        {
            var (sp, mapper) = CreateTestContext();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantCtx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

            var sizes = new List<Size> { new Size { SizeId = 1, SizeName = "M" } };
            var uow = new FakeUnitOfWork(sizes, db);
            var fakeImage = new FakeImageStorageService();
            var handler = new CreateProductHandler(uow, mapper, fakeImage, tenantCtx, db);

            var req = new CreateProductCommand(new ProductDto
            {
                Name = "Stocked Kirana Lentils",
                SKU = "LEN-RED-01",
                CategoryId = 1,
                IndustryType = IndustryType.KiranaGrocery,
                BasePrice = 120m,
                CostPrice = 75m,
                ProductVariants = new List<ProductVariantDto>
                {
                    new ProductVariantDto
                    {
                        VariantSKU = "LEN-RED-1KG",
                        Price = 120m,
                        SalePrice = 110m,
                        CostPrice = 75m,
                        Inventory = 50
                    }
                }
            });

            var result = await handler.Handle(req, CancellationToken.None);

            result.Success.Should().BeTrue();

            // Verify initial StockIn ledger entry was automatically created in the database
            var tx = await db.InventoryTransactions.FirstOrDefaultAsync(t => t.TransactionType == InventoryTransactionType.StockIn);
            tx.Should().NotBeNull();
            tx!.QuantityDelta.Should().Be(50);
            tx.ResultingStock.Should().Be(50);
            tx.UnitCostPrice.Should().Be(75m);
            tx.Notes.Should().Contain("Initial stock-in");
        }

        [Fact]
        public async Task RecordInventoryAdjustment_StockIn_Increments_Inventory_And_Writes_Transaction()
        {
            var (sp, _) = CreateTestContext();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantCtx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

            var prod = new Product
            {
                TenantId = 1,
                Name = "Denim Jeans",
                SKU = "DNM-001",
                BasePrice = 1999m,
                CostPrice = 900m
            };
            db.Product.Add(prod);
            await db.SaveChangesAsync();

            var variant = new ProductVariant
            {
                ProductId = prod.ProductId,
                VariantSKU = "DNM-001-32",
                Price = 1999m,
                CostPrice = 900m,
                Inventory = 15
            };
            db.ProductVariants.Add(variant);
            await db.SaveChangesAsync();

            var handler = new RecordInventoryAdjustmentCommandHandler(db, tenantCtx);

            var cmd = new RecordInventoryAdjustmentCommand(new RecordInventoryAdjustmentRequest
            {
                ProductVariantId = variant.ProductVariantId,
                TransactionType = InventoryTransactionType.StockIn,
                QuantityDelta = 25, // Receiving 25 more units
                UnitCostPrice = 880m,
                Notes = "Shipment received from supplier"
            }, userId: 5);

            var response = await handler.Handle(cmd, CancellationToken.None);

            response.Success.Should().BeTrue();
            response.Content.Should().NotBeNull();
            response.Content!.ResultingStock.Should().Be(40); // 15 + 25

            // Verify database state
            var updatedVariant = await db.ProductVariants.FindAsync(variant.ProductVariantId);
            updatedVariant!.Inventory.Should().Be(40);
            updatedVariant.CostPrice.Should().Be(880m);

            var ledgerEntry = await db.InventoryTransactions.FirstOrDefaultAsync(t => t.TransactionId == response.Content.TransactionId);
            ledgerEntry.Should().NotBeNull();
            ledgerEntry!.QuantityDelta.Should().Be(25);
            ledgerEntry.TransactionType.Should().Be(InventoryTransactionType.StockIn);
            ledgerEntry.RecordedByUserId.Should().Be(5);
        }

        [Fact]
        public async Task RecordInventoryAdjustment_Rejects_Excessive_Deduction_Beyond_Available_Stock()
        {
            var (sp, _) = CreateTestContext();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantCtx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

            var prod = new Product
            {
                TenantId = 1,
                Name = "T-Shirt",
                SKU = "TSH-001",
                BasePrice = 499m,
                CostPrice = 200m
            };
            db.Product.Add(prod);
            await db.SaveChangesAsync();

            var variant = new ProductVariant
            {
                ProductId = prod.ProductId,
                VariantSKU = "TSH-RED-S",
                Price = 499m,
                CostPrice = 200m,
                Inventory = 8 // Only 8 left
            };
            db.ProductVariants.Add(variant);
            await db.SaveChangesAsync();

            var handler = new RecordInventoryAdjustmentCommandHandler(db, tenantCtx);

            var cmd = new RecordInventoryAdjustmentCommand(new RecordInventoryAdjustmentRequest
            {
                ProductVariantId = variant.ProductVariantId,
                TransactionType = InventoryTransactionType.DamageAdjustment,
                QuantityDelta = -20 // Attempting to deduct 20 when only 8 available
            });

            var response = await handler.Handle(cmd, CancellationToken.None);

            response.Success.Should().BeFalse();
            response.Message.Should().Contain("Cannot reduce stock by 20 units. Current inventory is only 8.");

            // Verify variant inventory was not changed
            var untouchedVariant = await db.ProductVariants.FindAsync(variant.ProductVariantId);
            untouchedVariant!.Inventory.Should().Be(8);
        }

        [Fact]
        public async Task GetInventoryLedger_Returns_Paginated_Transactions_For_Tenant()
        {
            var (sp, _) = CreateTestContext();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantCtx = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantCtx.SetTenant(new Tenant { TenantId = 1, Slug = "default" });
            tenantCtx.SetSuperAdminMode(false);

            var prod = new Product { ProductId = 10, TenantId = 1, Name = "Item A", SKU = "A-1" };
            db.Product.Add(prod);
            var variant = new ProductVariant { ProductVariantId = 20, ProductId = 10, Price = 100m, CostPrice = 50m, Inventory = 30 };
            db.ProductVariants.Add(variant);

            // Add transactions
            db.InventoryTransactions.Add(new InventoryTransaction
            {
                TenantId = 1,
                ProductVariantId = 20,
                TransactionType = InventoryTransactionType.StockIn,
                QuantityDelta = 30,
                ResultingStock = 30,
                CreatedAt = DateTime.UtcNow.AddHours(-2)
            });
            db.InventoryTransactions.Add(new InventoryTransaction
            {
                TenantId = 1,
                ProductVariantId = 20,
                TransactionType = InventoryTransactionType.SaleStockOut,
                QuantityDelta = -2,
                ResultingStock = 28,
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            });
            // Transaction for a different tenant
            db.InventoryTransactions.Add(new InventoryTransaction
            {
                TenantId = 2,
                ProductVariantId = 99,
                TransactionType = InventoryTransactionType.StockIn,
                QuantityDelta = 100,
                ResultingStock = 100,
                CreatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();

            var queryHandler = new GetInventoryLedgerQueryHandler(db, tenantCtx);
            var query = new GetInventoryLedgerQuery(pageNumber: 1, pageSize: 10);

            var result = await queryHandler.Handle(query, CancellationToken.None);

            result.Success.Should().BeTrue();
            result.Content.Should().NotBeNull();
            result.Content!.Transactions.Should().HaveCount(2, "tenant #1 must only see its own 2 transactions");
            result.Content.Transactions.Should().OnlyContain(t => t.TenantId == 1);
        }

        [Fact]
        public async Task OrderPlacement_Decrements_Inventory_And_Logs_SaleStockOut()
        {
            var (sp, _) = CreateTestContext();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var prod = new Product
            {
                ProductId = 100,
                TenantId = 1,
                Name = "Gourmet Pasta Bowl",
                SKU = "FDL-PST-01",
                BasePrice = 280m,
                CostPrice = 110m
            };
            db.Product.Add(prod);

            var variant = new ProductVariant
            {
                ProductVariantId = 200,
                ProductId = 100,
                VariantSKU = "FDL-PST-01-REG",
                Price = 280m,
                CostPrice = 110m,
                Inventory = 25
            };
            db.ProductVariants.Add(variant);

            var customer = new Customer
            {
                Id = 1,
                UserName = "buyer1",
                Email = "buyer@dukaanonline.com",
                FirstName = "Test",
                LastName = "Customer",
                Address = "123 Main St"
            };
            db.Customer.Add(customer);
            await db.SaveChangesAsync();

            var fakeEmail = new FakeEmailService();
            var orderHandler = new CreateOrderCommandHandler(db, fakeEmail);

            var orderCmd = new CreateOrderCommand(1, new CreateOrderRequest
            {
                CustomerId = 1,
                Total = 560m,
                Subtotal = 560m,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest
                    {
                        ProductId = 100,
                        ProductVariantId = 200,
                        Quantity = 2,
                        Price = 280m
                    }
                }
            });

            var orderResult = await orderHandler.Handle(orderCmd, CancellationToken.None);

            orderResult.Success.Should().BeTrue();

            // Verify inventory decreased atomically from 25 to 23
            var updatedVariant = await db.ProductVariants.FindAsync(200);
            updatedVariant!.Inventory.Should().Be(23);

            // Verify immutable SaleStockOut transaction recorded in ledger
            var saleTx = await db.InventoryTransactions.FirstOrDefaultAsync(t => t.TransactionType == InventoryTransactionType.SaleStockOut);
            saleTx.Should().NotBeNull();
            saleTx!.ProductVariantId.Should().Be(200);
            saleTx.QuantityDelta.Should().Be(-2);
            saleTx.ResultingStock.Should().Be(23);
            saleTx.UnitCostPrice.Should().Be(110m);
        }
    }
}
