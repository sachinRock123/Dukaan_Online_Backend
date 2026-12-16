using Application.DTO;
using Application.Features.Analytics.Queries;
using Application.Features.Tenants.Commands;
using Application.Interfaces;
using Domain.Entities;
using FluentAssertions;
using InfraStructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase4SellerKpiAndCogsTests
    {
        private class TestTenantContext : ITenantContext
        {
            public int? CurrentTenantId { get; set; } = 1;
            public string? CurrentTenantSlug { get; set; } = "default";
            public Tenant? CurrentTenant { get; set; }
            public bool IsSuperAdminRequest { get; set; } = false;

            public void SetTenant(Tenant tenant)
            {
                CurrentTenant = tenant;
                CurrentTenantId = tenant.TenantId;
                CurrentTenantSlug = tenant.Slug;
            }

            public void SetSuperAdminMode(bool isSuperAdmin)
            {
                IsSuperAdminRequest = isSuperAdmin;
            }
        }

        private ApplicationDbContext CreateInMemoryDbContext(int tenantId = 1)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var tenantContext = new TestTenantContext { CurrentTenantId = tenantId };
            return new ApplicationDbContext(options, tenantContext);
        }

        [Fact]
        public async Task GetSellerAnalytics_Calculates_True_NetProfit_And_COGS_Accurately()
        {
            // Arrange - Current tenant is Tenant #10
            using var dbContext = CreateInMemoryDbContext(tenantId: 10);

            var tenant = new Tenant
            {
                TenantId = 10,
                Slug = "royal-sweets",
                StoreName = "Royal Sweets & Restaurant",
                IndustryType = IndustryType.FoodRestaurant,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };
            await dbContext.Tenants.AddAsync(tenant);

            var category = new Category { CategoryId = 1, TenantId = 10, Name = "Main Course" };
            await dbContext.Category.AddAsync(category);

            var product = new Product
            {
                ProductId = 101,
                TenantId = 10,
                Name = "Paneer Butter Masala",
                SKU = "RSR-PBM-01",
                CategoryId = 1,
                BasePrice = 300m,
                CostPrice = 120m, // Unit cost of goods
                TaxPercentage = 5m
            };
            await dbContext.Product.AddAsync(product);

            var variant = new ProductVariant
            {
                ProductVariantId = 201,
                ProductId = 101,
                VariantName = "Full Plate",
                Price = 300m,
                CostPrice = 120m,
                Inventory = 25
            };
            await dbContext.ProductVariants.AddAsync(variant);

            // Valid Order: Total = 630 (2 items @ 300 = 600, Tax = 30, Cost = 2 * 120 = 240)
            var order1 = new Order
            {
                OrderId = 1001,
                TenantId = 10,
                CustomerId = 1,
                OrderDate = DateTime.UtcNow,
                Subtotal = 600m,
                Tax = 30m,
                Total = 630m,
                TotalCostOfGoods = 240m,
                Status = "Delivered",
                OrderItems = new List<OrderItem>
                {
                    new()
                    {
                        OrderItemId = 5001,
                        OrderId = 1001,
                        ProductId = 101,
                        ProductVariantId = 201,
                        Quantity = 2,
                        Price = 300m,
                        UnitCostPrice = 120m,
                        TotalPrice = 600m
                    }
                }
            };

            // Cancelled Order: Should NOT contribute to revenue or profit
            var cancelledOrder = new Order
            {
                OrderId = 1002,
                TenantId = 10,
                CustomerId = 2,
                OrderDate = DateTime.UtcNow,
                Subtotal = 300m,
                Tax = 15m,
                Total = 315m,
                TotalCostOfGoods = 120m,
                Status = "Cancelled",
                OrderItems = new List<OrderItem>
                {
                    new()
                    {
                        OrderItemId = 5002,
                        OrderId = 1002,
                        ProductId = 101,
                        ProductVariantId = 201,
                        Quantity = 1,
                        Price = 300m,
                        UnitCostPrice = 120m,
                        TotalPrice = 300m
                    }
                }
            };

            await dbContext.Order.AddRangeAsync(order1, cancelledOrder);
            await dbContext.SaveChangesAsync();

            var handler = new GetSellerAnalyticsQueryHandler(dbContext);

            // Act
            var result = await handler.Handle(new GetSellerAnalyticsQuery(), CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.TotalOrders.Should().Be(2); // Total order count includes all records for this tenant
            result.TotalRevenue.Should().Be(630m); // Cancelled order excluded from revenue
            result.TotalCostOfGoods.Should().Be(240m); // COGS strictly corresponds to fulfilled items
            result.TotalTaxes.Should().Be(30m);
            // Net Profit = Revenue (630) - COGS (240) - Taxes (30) = 360
            result.NetProfit.Should().Be(360m);
            // Profit Margin = (360 / 630) * 100 = 57.14%
            result.ProfitMarginPercentage.Should().Be(57.14m);
            result.InventoryHealth.InStockVariants.Should().Be(1);
            result.InventoryHealth.OutOfStockVariants.Should().Be(0);
        }

        [Fact]
        public async Task GetSellerAnalytics_TimeRange_Filter_Restricts_Orders_Appropriately()
        {
            // Arrange - Current tenant is Tenant #11
            using var dbContext = CreateInMemoryDbContext(tenantId: 11);

            var tenant = new Tenant
            {
                TenantId = 11,
                Slug = "fresh-kirana",
                StoreName = "Fresh Kirana",
                IndustryType = IndustryType.KiranaGrocery,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };
            await dbContext.Tenants.AddAsync(tenant);

            var category = new Category { CategoryId = 2, TenantId = 11, Name = "Grocery" };
            await dbContext.Category.AddAsync(category);

            var product = new Product
            {
                ProductId = 102,
                TenantId = 11,
                Name = "Aashirvaad Atta 5kg",
                SKU = "KIR-ATT-05",
                CategoryId = 2,
                BasePrice = 250m,
                CostPrice = 200m
            };
            await dbContext.Product.AddAsync(product);

            var today = DateTime.UtcNow.Date;

            // Order today
            var orderToday = new Order
            {
                OrderId = 2001,
                TenantId = 11,
                CustomerId = 10,
                OrderDate = today.AddHours(2),
                Subtotal = 250m,
                Total = 250m,
                TotalCostOfGoods = 200m,
                Status = "Delivered"
            };

            // Order 10 days ago (outside 'week' window, inside 'month' window)
            var orderOld = new Order
            {
                OrderId = 2002,
                TenantId = 11,
                CustomerId = 11,
                OrderDate = today.AddDays(-10),
                Subtotal = 500m,
                Total = 500m,
                TotalCostOfGoods = 400m,
                Status = "Delivered"
            };

            await dbContext.Order.AddRangeAsync(orderToday, orderOld);
            await dbContext.SaveChangesAsync();

            var handler = new GetSellerAnalyticsQueryHandler(dbContext);

            // Act - query for 'today'
            var todayResult = await handler.Handle(new GetSellerAnalyticsQuery("today"), CancellationToken.None);
            // Act - query for 'week'
            var weekResult = await handler.Handle(new GetSellerAnalyticsQuery("week"), CancellationToken.None);
            // Act - query for 'month'
            var monthResult = await handler.Handle(new GetSellerAnalyticsQuery("month"), CancellationToken.None);

            // Assert
            todayResult.TotalOrders.Should().Be(1);
            todayResult.TotalRevenue.Should().Be(250m);
            todayResult.NetProfit.Should().Be(50m); // 250 - 200

            weekResult.TotalOrders.Should().Be(1);
            weekResult.TotalRevenue.Should().Be(250m);

            monthResult.TotalOrders.Should().Be(2);
            monthResult.TotalRevenue.Should().Be(750m);
            monthResult.NetProfit.Should().Be(150m); // (250-200) + (500-400)
        }

        [Fact]
        public async Task UpdateTenantSettings_Allows_StoreAdmin_To_Update_Branding_And_Operational_Settings()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext(tenantId: 15);
            var tenant = new Tenant
            {
                TenantId = 15,
                Slug = "craft-boutique",
                StoreName = "Craft Boutique",
                IndustryType = IndustryType.ClothingFashion,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };
            await dbContext.Tenants.AddAsync(tenant);

            var membership = new TenantUserMembership
            {
                TenantId = 15,
                UserId = 88,
                Role = "StoreAdmin",
                Status = MembershipStatus.Active,
                AssignedAt = DateTime.UtcNow
            };
            await dbContext.TenantUserMemberships.AddAsync(membership);
            await dbContext.SaveChangesAsync();

            var tenantContext = new TestTenantContext { CurrentTenantId = 15 };
            var handler = new UpdateTenantSettingsCommandHandler(dbContext, tenantContext);

            var command = new UpdateTenantSettingsCommand(
                TenantId: 15,
                Request: new UpdateTenantSettingsDto
                {
                    LogoUrl = "https://craftboutique.com/logo.png",
                    PrimaryColor = "#047857",
                    AccentColor = "#d97706",
                    FreeShippingThreshold = 1499m,
                    DefaultShippingFee = 75m,
                    TaxPercentage = 12.0m,
                    HeroTitle = "Handwoven Festive Kurtas"
                },
                CurrentUserId: 88,
                IsSuperAdmin: false,
                RemoteIpAddress: "127.0.0.1"
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content!.PrimaryColor.Should().Be("#047857");
            result.Content.AccentColor.Should().Be("#d97706");
            result.Content.FreeShippingThreshold.Should().Be(1499m);
            result.Content.TaxPercentage.Should().Be(12.0m);
            result.Content.LogoUrl.Should().Be("https://craftboutique.com/logo.png");

            // Verify in database
            var savedSettings = await dbContext.TenantSettings.FirstOrDefaultAsync(s => s.TenantId == 15);
            savedSettings.Should().NotBeNull();
            savedSettings!.PrimaryColor.Should().Be("#047857");
            savedSettings.FreeShippingThreshold.Should().Be(1499m);
        }

        [Fact]
        public async Task UpdateTenantSettings_Rejects_NonStoreAdmin_With_Forbidden()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext(tenantId: 16);
            var tenant = new Tenant
            {
                TenantId = 16,
                Slug = "patel-provisions",
                StoreName = "Patel Provisions",
                IndustryType = IndustryType.KiranaGrocery,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };
            await dbContext.Tenants.AddAsync(tenant);

            // User 99 is only a StoreSeller or StoreCustomer, NOT StoreAdmin
            var membership = new TenantUserMembership
            {
                TenantId = 16,
                UserId = 99,
                Role = "StoreSeller",
                Status = MembershipStatus.Active,
                AssignedAt = DateTime.UtcNow
            };
            await dbContext.TenantUserMemberships.AddAsync(membership);
            await dbContext.SaveChangesAsync();

            var tenantContext = new TestTenantContext { CurrentTenantId = 16 };
            var handler = new UpdateTenantSettingsCommandHandler(dbContext, tenantContext);

            var command = new UpdateTenantSettingsCommand(
                TenantId: 16,
                Request: new UpdateTenantSettingsDto
                {
                    PrimaryColor = "#ff0000"
                },
                CurrentUserId: 99,
                IsSuperAdmin: false,
                RemoteIpAddress: "127.0.0.1"
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeFalse();
            result.Message.Should().Contain("Forbidden");
        }

        [Fact]
        public async Task UpdateTenantSettings_Evicts_MemoryCache_Immediately()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext(tenantId: 17);
            var memoryCache = new MemoryCache(new MemoryCacheOptions());

            var tenant = new Tenant
            {
                TenantId = 17,
                Slug = "urban-denim",
                StoreName = "Urban Denim",
                CustomDomain = "www.urbandenim.in",
                IndustryType = IndustryType.ClothingFashion,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };
            await dbContext.Tenants.AddAsync(tenant);

            var membership = new TenantUserMembership
            {
                TenantId = 17,
                UserId = 55,
                Role = "StoreAdmin",
                Status = MembershipStatus.Active,
                AssignedAt = DateTime.UtcNow
            };
            await dbContext.TenantUserMemberships.AddAsync(membership);
            await dbContext.SaveChangesAsync();

            // Populate cache
            memoryCache.Set("tenant:id:17", tenant);
            memoryCache.Set("tenant:slug:urban-denim", tenant);
            memoryCache.Set("tenant:host:www.urbandenim.in", tenant);
            memoryCache.Set("tenant:default", tenant);

            var tenantContext = new TestTenantContext { CurrentTenantId = 17 };
            var handler = new UpdateTenantSettingsCommandHandler(dbContext, tenantContext, memoryCache);

            var command = new UpdateTenantSettingsCommand(
                TenantId: 17,
                Request: new UpdateTenantSettingsDto
                {
                    PrimaryColor = "#1e3a8a",
                    AccentColor = "#f59e0b"
                },
                CurrentUserId: 55,
                IsSuperAdmin: false,
                RemoteIpAddress: "127.0.0.1"
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();

            // Verify cache keys are evicted immediately so next request fetches updated branding
            memoryCache.TryGetValue("tenant:id:17", out _).Should().BeFalse("Tenant ID cache key must be purged");
            memoryCache.TryGetValue("tenant:slug:urban-denim", out _).Should().BeFalse("Tenant slug cache key must be purged");
            memoryCache.TryGetValue("tenant:host:www.urbandenim.in", out _).Should().BeFalse("Tenant host cache key must be purged");
            memoryCache.TryGetValue("tenant:default", out _).Should().BeFalse("Default tenant cache key must be purged");
        }
    }
}
