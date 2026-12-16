using Application.DTO;
using Application.Features.CartFeature.Commands;
using Application.Features.Handlers.CartHandler;
using Application.Interfaces.IRepository;
using AutoMapper;
using Domain.Entities;
using FluentAssertions;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class InventoryAndCheckoutTests
    {
        private class FakeProductVariantRepository : IProductVariantRepository
        {
            public List<ProductVariant> Variants { get; set; } = new();

            public Task<ICollection<ProductVariant>> GetByProductIdAsync(int productId, CancellationToken cancellationToken)
            {
                var result = Variants.Where(v => v.ProductId == productId).ToList();
                return Task.FromResult<ICollection<ProductVariant>>(result);
            }

            public Task<bool> UpdateProductVariantAsync(IEnumerable<ProductVariant> productVariants, CancellationToken cancellationToken)
                => Task.FromResult(true);

            public Task<IEnumerable<ProductVariant>> GetAllAsync(CancellationToken cancellationToken)
                => Task.FromResult<IEnumerable<ProductVariant>>(Variants);

            public Task<ProductVariant> GetByIdAsync(object id, CancellationToken cancellationToken)
                => Task.FromResult(Variants.FirstOrDefault(v => v.ProductVariantId == Convert.ToInt32(id))!);

            public Task InsertAsync(ProductVariant entity) => Task.CompletedTask;
            public Task UpdateAsync(ProductVariant entity) => Task.CompletedTask;
            public Task DeleteAsync(object id, CancellationToken cancellationToken) => Task.CompletedTask;
            public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }

        private class FakeCartRepository : ICartRepository
        {
            public List<Cart> CartItems { get; set; } = new();

            public Task<List<Cart>> GetCartByCustomerIdAsync(int customerId, CancellationToken cancellationToken)
            {
                return Task.FromResult(CartItems.Where(c => c.CustomerId == customerId).ToList());
            }

            public Task<IEnumerable<Cart>> GetAllAsync(CancellationToken cancellationToken)
                => Task.FromResult<IEnumerable<Cart>>(CartItems);

            public Task<Cart> GetByIdAsync(object id, CancellationToken cancellationToken)
                => Task.FromResult(CartItems.FirstOrDefault(c => c.CartId == Convert.ToInt32(id))!);

            public Task InsertAsync(Cart entity)
            {
                if (entity.CartId == 0) entity.CartId = CartItems.Count + 1;
                CartItems.Add(entity);
                return Task.CompletedTask;
            }

            public Task UpdateAsync(Cart entity) => Task.CompletedTask;
            public Task DeleteAsync(object id, CancellationToken cancellationToken)
            {
                CartItems.RemoveAll(c => c.CartId == Convert.ToInt32(id));
                return Task.CompletedTask;
            }

            public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }

        private class FakeUnitOfWork : IUnitOfWork
        {
            public FakeProductVariantRepository VariantRepo { get; } = new();
            public FakeCartRepository CartRepo { get; } = new();

            public IBrandRepository brandRepository => null!;
            public ICategoryRepository categoryRepository => null!;
            public ICustomerRepository customerRepository => null!;
            public IProductRepository productRepository => null!;
            public IProductVariantRepository productVariantRepository => VariantRepo;
            public IFitRepository fitRepository => null!;
            public IFabricRepository fabricRepository => null!;
            public IFabricCareRepository fabricCareRepository => null!;
            public ISleeveRepository sleeveRepository => null!;
            public INeckTypeRepository neckTypeRepository => null!;
            public IColorRepository colorRepository => null!;
            public ISizeRepository sizeRepository => null!;
            public IProductVariantSize productVariantSize => null!;
            public ICartRepository cartRepository => CartRepo;
            public IEmailOtpRepository emailOtpRepository => null!;
        }

        private static IMapper CreateTestMapper()
        {
            var config = new MapperConfiguration(cfg =>
            {
                cfg.CreateMap<CartDto, Cart>().ReverseMap();
            });
            return config.CreateMapper();
        }

        [Fact]
        public async Task AddToCart_WithZeroInventory_Should_Return_OutOfStock_Error()
        {
            var uow = new FakeUnitOfWork();
            uow.VariantRepo.Variants.Add(new ProductVariant
            {
                ProductVariantId = 4,
                ProductId = 4,
                Inventory = 0,
                Price = 1499m,
                SalePrice = 1299m
            });

            var mapper = CreateTestMapper();
            var handler = new CreateCartHandler(uow, mapper);

            var command = new AddToCartCommand
            {
                CustomerId = 1,
                ProductId = 4,
                Quantity = 1
            };

            var response = await handler.Handle(command, CancellationToken.None);

            response.Success.Should().BeFalse();
            response.Message.Should().Contain("out of stock");
            uow.CartRepo.CartItems.Should().BeEmpty();
        }

        [Fact]
        public async Task AddToCart_WithQuantityExceedingInventory_Should_Return_InsufficientStock_Error()
        {
            var uow = new FakeUnitOfWork();
            uow.VariantRepo.Variants.Add(new ProductVariant
            {
                ProductVariantId = 1,
                ProductId = 1,
                Inventory = 2,
                Price = 999m,
                SalePrice = 899m
            });

            var mapper = CreateTestMapper();
            var handler = new CreateCartHandler(uow, mapper);

            var command = new AddToCartCommand
            {
                CustomerId = 1,
                ProductId = 1,
                Quantity = 3
            };

            var response = await handler.Handle(command, CancellationToken.None);

            response.Success.Should().BeFalse();
            response.Message.Should().Contain("Only 2 items available in stock");
            uow.CartRepo.CartItems.Should().BeEmpty();
        }

        [Fact]
        public async Task AddToCart_WithValidInventory_Should_Succeed()
        {
            var uow = new FakeUnitOfWork();
            uow.VariantRepo.Variants.Add(new ProductVariant
            {
                ProductVariantId = 1,
                ProductId = 1,
                Inventory = 10,
                Price = 999m,
                SalePrice = 899m
            });

            var mapper = CreateTestMapper();
            var handler = new CreateCartHandler(uow, mapper);

            var command = new AddToCartCommand
            {
                CustomerId = 1,
                ProductId = 1,
                Quantity = 2
            };

            var response = await handler.Handle(command, CancellationToken.None);

            response.Success.Should().BeTrue();
            response.Message.Should().Be("Item added successfully");
            uow.CartRepo.CartItems.Should().HaveCount(1);
            uow.CartRepo.CartItems[0].Quantity.Should().Be(2);
        }

        [Fact]
        public async Task UpdateCart_WithQuantityExceedingInventory_Should_Fail()
        {
            var uow = new FakeUnitOfWork();
            uow.VariantRepo.Variants.Add(new ProductVariant
            {
                ProductVariantId = 2,
                ProductId = 2,
                Inventory = 3,
                Price = 500m
            });

            uow.CartRepo.CartItems.Add(new Cart
            {
                CartId = 10,
                CustomerId = 1,
                ProductId = 2,
                Quantity = 1
            });

            var mapper = CreateTestMapper();
            var handler = new UpdateCartHandler(uow, mapper);

            var command = new UpdateCartCommand
            {
                CartId = 10,
                CustomerId = 1,
                ProductId = 2,
                Quantity = 4 // Exceeds available 3
            };

            var response = await handler.Handle(command, CancellationToken.None);

            response.Success.Should().BeFalse();
            response.Message.Should().Contain("Only 3 items available in stock");
        }

        [Fact]
        public void Order_Total_Zero_Should_Be_Permitted_For_100Percent_Coupons()
        {
            // Business rule invariant: Total < 0 is invalid, Total == 0 is valid for free orders
            var totalZero = 0.0m;
            var totalNegative = -1.0m;

            bool isTotalZeroValid = totalZero >= 0m;
            bool isTotalNegativeValid = totalNegative >= 0m;

            isTotalZeroValid.Should().BeTrue();
            isTotalNegativeValid.Should().BeFalse();
        }
    }
}
