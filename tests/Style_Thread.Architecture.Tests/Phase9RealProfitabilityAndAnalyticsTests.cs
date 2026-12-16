using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Features.Analytics.DTOs;
using Application.Features.Analytics.Queries;
using Application.Interfaces;
using Domain.Entities;
using FluentAssertions;
using InfraStructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase9RealProfitabilityAndAnalyticsTests
    {
        private class TestTenantContext : ITenantContext
        {
            public int? CurrentTenantId { get; set; } = 20;
            public string? CurrentTenantSlug { get; set; } = "profit-analytics-store";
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

        private (IServiceProvider sp, ApplicationDbContext db) CreateTestContext()
        {
            var services = new ServiceCollection();
            var dbName = "Phase9AnalyticsDb_" + Guid.NewGuid().ToString("N");

            var tenantContext = new TestTenantContext { CurrentTenantId = 20 };
            services.AddSingleton<ITenantContext>(tenantContext);

            services.AddDbContext<ApplicationDbContext>(opts =>
                opts.UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));

            services.AddScoped<IApplicationDbcontext>(sp => sp.GetRequiredService<ApplicationDbContext>());

            var sp = services.BuildServiceProvider();
            var db = sp.GetRequiredService<ApplicationDbContext>();

            // Seed Tenant
            db.Tenants.Add(new Tenant
            {
                TenantId = 20,
                StoreName = "Profit Analytics Test Store",
                Slug = "profit-analytics-store",
                Status = TenantStatus.Active
            });

            db.SaveChanges();
            return (sp, db);
        }

        [Fact]
        public async Task GrossRevenue_COGS_GrossProfit_NetProfit_Calculated_Accurately()
        {
            // Arrange
            var (_, db) = CreateTestContext();

            // Product 1: Selling Price = 1000, Cost Price = 400
            var product1 = new Product
            {
                ProductId = 501,
                TenantId = 20,
                Name = "Premium Linen Shirt",
                SKU = "PL-SHIRT-01",
                BasePrice = 1000m,
                CostPrice = 400m,
                CategoryId = 1,
                ListedOn = DateTime.UtcNow.AddMonths(-2)
            };

            var variant1 = new ProductVariant
            {
                ProductVariantId = 601,
                ProductId = 501,
                VariantSKU = "PL-SHIRT-01-L",
                Price = 1000m,
                CostPrice = 400m,
                Inventory = 50
            };

            product1.ProductVariants.Add(variant1);
            db.Product.Add(product1);

            // Order 1: 5 units of Product 1
            // Subtotal = 5000, Discount = 0, Tax = 250, Total = 5250
            // COGS = 5 * 400 = 2000
            var order1 = new Order
            {
                OrderId = 701,
                TenantId = 20,
                CustomerId = 1,
                OrderDate = DateTime.UtcNow.AddDays(-2),
                Subtotal = 5000m,
                Tax = 250m,
                Total = 5250m,
                TotalCostOfGoods = 2000m,
                Status = "Delivered",
                OrderItems = new List<OrderItem>
                {
                    new()
                    {
                        OrderItemId = 801,
                        OrderId = 701,
                        ProductId = 501,
                        ProductVariantId = 601,
                        Quantity = 5,
                        Price = 1000m,
                        UnitCostPrice = 400m,
                        TotalPrice = 5000m
                    }
                }
            };

            // Order 2: 2 units of Product 1 (Subtotal = 2000, Tax = 100, Total = 2100, COGS = 800)
            var order2 = new Order
            {
                OrderId = 702,
                TenantId = 20,
                CustomerId = 2,
                OrderDate = DateTime.UtcNow.AddDays(-1),
                Subtotal = 2000m,
                Tax = 100m,
                Total = 2100m,
                TotalCostOfGoods = 800m,
                Status = "Paid",
                OrderItems = new List<OrderItem>
                {
                    new()
                    {
                        OrderItemId = 802,
                        OrderId = 702,
                        ProductId = 501,
                        ProductVariantId = 601,
                        Quantity = 2,
                        Price = 1000m,
                        UnitCostPrice = 400m,
                        TotalPrice = 2000m
                    }
                }
            };

            // Return Request: 1 unit returned and refunded (RefundAmount = 1050)
            var returnReq = new ReturnRequest
            {
                ReturnRequestId = 901,
                TenantId = 20,
                OrderId = 701,
                CustomerId = 1,
                Reason = "Size Fit Issue",
                Status = ReturnStatus.Refunded,
                RefundAmount = 1050m,
                RequestedAt = DateTime.UtcNow.AddHours(-12)
            };

            db.Order.AddRange(order1, order2);
            db.ReturnRequests.Add(returnReq);
            await db.SaveChangesAsync();

            var handler = new GetSellerAnalyticsQueryHandler(db);

            // Act
            var result = await handler.Handle(new GetSellerAnalyticsQuery(), CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            // Total Revenue = 5250 + 2100 = 7350
            result.TotalRevenue.Should().Be(7350m);
            result.GrossRevenue.Should().Be(7350m);

            // Total COGS = 2000 + 800 = 2800
            result.TotalCostOfGoods.Should().Be(2800m);
            result.COGS.Should().Be(2800m);

            // Gross Profit = 7350 - 2800 = 4550
            result.GrossProfit.Should().Be(4550m);
            // Gross Profit Margin = (4550 / 7350) * 100 = 61.90%
            result.GrossProfitMarginPercentage.Should().Be(61.90m);

            // Taxes = 250 + 100 = 350
            result.TotalTaxes.Should().Be(350m);

            // Returns Loss = 1050
            result.ReturnsLoss.Should().Be(1050m);

            // Net Profit = Revenue (7350) - COGS (2800) - Taxes (350) - ReturnsLoss (1050) = 3150
            result.NetProfit.Should().Be(3150m);
            // Net Profit Margin = (3150 / 7350) * 100 = 42.86%
            result.NetProfitMarginPercentage.Should().Be(42.86m);
            result.ProfitMarginPercentage.Should().Be(42.86m);

            // Gateway Fees (2% of 7350) = 147.00
            result.PaymentGatewayFees.Should().Be(147.00m);
        }

        [Fact]
        public async Task DeadStock_Identification_Detects_ZeroSale_Inventory_And_Calculates_Locked_Capital()
        {
            // Arrange
            var (_, db) = CreateTestContext();

            // Product A: 20 units in stock @ 500 cost = 10,000 locked capital (0 sales)
            var deadProduct = new Product
            {
                ProductId = 510,
                TenantId = 20,
                Name = "Old Winter Overcoat",
                SKU = "COAT-WINT-01",
                BasePrice = 1200m,
                CostPrice = 500m,
                CategoryId = 1,
                ListedOn = DateTime.UtcNow.AddDays(-60)
            };
            var deadVariant = new ProductVariant
            {
                ProductVariantId = 610,
                ProductId = 510,
                VariantSKU = "COAT-WINT-01-XL",
                Price = 1200m,
                CostPrice = 500m,
                Inventory = 20
            };
            deadProduct.ProductVariants.Add(deadVariant);

            // Product B: 10 units in stock @ 200 cost, has active sales
            var activeProduct = new Product
            {
                ProductId = 511,
                TenantId = 20,
                Name = "Active Cotton Tee",
                SKU = "TEE-COT-01",
                BasePrice = 499m,
                CostPrice = 200m,
                CategoryId = 1,
                ListedOn = DateTime.UtcNow.AddDays(-10)
            };
            var activeVariant = new ProductVariant
            {
                ProductVariantId = 611,
                ProductId = 511,
                VariantSKU = "TEE-COT-01-M",
                Price = 499m,
                CostPrice = 200m,
                Inventory = 10
            };
            activeProduct.ProductVariants.Add(activeVariant);

            db.Product.AddRange(deadProduct, activeProduct);

            // Sale strictly for active product
            var saleOrder = new Order
            {
                OrderId = 710,
                TenantId = 20,
                CustomerId = 1,
                OrderDate = DateTime.UtcNow,
                Subtotal = 499m,
                Total = 499m,
                Status = "Delivered",
                OrderItems = new List<OrderItem>
                {
                    new()
                    {
                        OrderItemId = 810,
                        OrderId = 710,
                        ProductId = 511,
                        ProductVariantId = 611,
                        Quantity = 1,
                        Price = 499m,
                        UnitCostPrice = 200m,
                        TotalPrice = 499m
                    }
                }
            };
            db.Order.Add(saleOrder);
            await db.SaveChangesAsync();

            var handler = new GetSellerAnalyticsQueryHandler(db);

            // Act
            var result = await handler.Handle(new GetSellerAnalyticsQuery(), CancellationToken.None);

            // Assert
            result.DeadStock.Should().NotBeNull();
            result.DeadStock.TotalLockedCapital.Should().Be(10000m, "20 units * 500 unit cost = 10,000 locked capital");
            result.DeadStock.TotalDeadStockUnits.Should().Be(20);

            result.DeadStock.DeadStockItems.Should().ContainSingle(d => d.VariantId == 610);
            var deadItem = result.DeadStock.DeadStockItems.First(d => d.VariantId == 610);
            deadItem.ProductName.Should().Be("Old Winter Overcoat");
            deadItem.LockedCapital.Should().Be(10000m);
            deadItem.StockQuantity.Should().Be(20);

            // Active product must NOT appear in dead stock
            result.DeadStock.DeadStockItems.Any(d => d.VariantId == 611).Should().BeFalse("Sold products cannot be classified as dead stock.");
        }

        [Fact]
        public async Task ReturnRateAnalytics_Computes_Return_Rate_And_Reason_Breakdown_Accurately()
        {
            // Arrange
            var (_, db) = CreateTestContext();

            // 4 Orders
            for (int i = 1; i <= 4; i++)
            {
                db.Order.Add(new Order
                {
                    OrderId = 720 + i,
                    TenantId = 20,
                    CustomerId = i,
                    OrderDate = DateTime.UtcNow.AddDays(-i),
                    Subtotal = 1000m,
                    Total = 1000m,
                    Status = "Delivered"
                });
            }

            // 2 Returns: One Defective, One Wrong Size
            db.ReturnRequests.AddRange(
                new ReturnRequest
                {
                    ReturnRequestId = 921,
                    TenantId = 20,
                    OrderId = 721,
                    CustomerId = 1,
                    Reason = "Defective / Damaged",
                    Status = ReturnStatus.Refunded,
                    RefundAmount = 500m
                },
                new ReturnRequest
                {
                    ReturnRequestId = 922,
                    TenantId = 20,
                    OrderId = 722,
                    CustomerId = 2,
                    Reason = "Wrong Size",
                    Status = ReturnStatus.Approved,
                    RefundAmount = 600m
                }
            );

            await db.SaveChangesAsync();
            var handler = new GetSellerAnalyticsQueryHandler(db);

            // Act
            var result = await handler.Handle(new GetSellerAnalyticsQuery(), CancellationToken.None);

            // Assert
            result.ReturnRateAnalytics.Should().NotBeNull();
            result.ReturnRateAnalytics.TotalReturnRequests.Should().Be(2);
            result.ReturnRateAnalytics.TotalRefundedAmount.Should().Be(1100m, "500 + 600 = 1100");
            // 2 returned orders out of 4 total orders = 50.00%
            result.ReturnRateAnalytics.ReturnRatePercentage.Should().Be(50.00m);
            result.ReturnRateAnalytics.ReasonBreakdown.Should().ContainKey("Defective / Damaged");
            result.ReturnRateAnalytics.ReasonBreakdown.Should().ContainKey("Wrong Size");
        }

        [Fact]
        public async Task GranularTrends_Provides_Daily_Weekly_Monthly_And_Yearly_Series()
        {
            // Arrange
            var (_, db) = CreateTestContext();
            var handler = new GetSellerAnalyticsQueryHandler(db);

            // Act
            var result = await handler.Handle(new GetSellerAnalyticsQuery(), CancellationToken.None);

            // Assert
            result.GranularTrends.Should().NotBeNull();
            result.GranularTrends.Daily.Should().NotBeEmpty("Daily trend points must be populated.");
            result.GranularTrends.Weekly.Should().NotBeEmpty("Weekly trend points must be populated.");
            result.GranularTrends.Monthly.Should().NotBeEmpty("Monthly trend points must be populated.");
            result.GranularTrends.Yearly.Should().NotBeEmpty("Yearly trend points must be populated.");
        }

        [Fact]
        public async Task Zero_Revenue_Safely_Guards_Against_Division_By_Zero()
        {
            // Arrange
            var (_, db) = CreateTestContext();
            var handler = new GetSellerAnalyticsQueryHandler(db);

            // Act
            var result = await handler.Handle(new GetSellerAnalyticsQuery(), CancellationToken.None);

            // Assert
            result.TotalRevenue.Should().Be(0m);
            result.GrossRevenue.Should().Be(0m);
            result.GrossProfitMarginPercentage.Should().Be(0m);
            result.NetProfitMarginPercentage.Should().Be(0m);
            result.ProfitMarginPercentage.Should().Be(0m);
            result.AverageOrderValue.Should().Be(0m);
        }
    }
}
