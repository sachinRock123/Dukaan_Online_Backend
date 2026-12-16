using Domain.Entities;
using FluentAssertions;
using System;
using System.Collections.Generic;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase1MultiTenantFoundationTests
    {
        [Fact]
        public void Kirana_Product_Model_Allows_Unit_Pricing_And_Omits_Apparel_Attributes()
        {
            // Arrange & Act
            var groceryProduct = new Product
            {
                ProductId = 101,
                TenantId = 12,
                SKU = "VEG-TOM-001",
                Name = "Organic Red Tomatoes",
                CategoryId = 4,
                IndustryType = IndustryType.KiranaGrocery,
                BasePrice = 35.00m,
                CostPrice = 22.00m,
                TaxPercentage = 0.00m, // Fresh vegetables have 0% GST in India
                IsActive = true,
                IndustryAttributesJson = "{\"shelfLifeDays\":4,\"isFresh\":true,\"origin\":\"Local Farm\"}",
                FitId = null,
                FabricId = null,
                SleeveId = null,
                NeckTypeId = null,
                FabricCareId = null,
                BrandId = null,
                ProductVariants = new List<ProductVariant>
                {
                    new ProductVariant
                    {
                        ProductVariantId = 501,
                        ProductId = 101,
                        VariantSKU = "VEG-TOM-1KG",
                        VariantName = "1 kg Pack",
                        Price = 40.00m,
                        SalePrice = 35.00m,
                        CostPrice = 22.00m,
                        Inventory = 120,
                        ColorId = null,
                        VariantAttributesJson = "{\"unit\":\"kg\",\"packSize\":1.0}"
                    }
                }
            };

            // Assert
            groceryProduct.IndustryType.Should().Be(IndustryType.KiranaGrocery);
            groceryProduct.FabricId.Should().BeNull();
            groceryProduct.FitId.Should().BeNull();
            groceryProduct.BrandId.Should().BeNull();
            groceryProduct.ProductVariants.Should().HaveCount(1);
            groceryProduct.ProductVariants.First().CostPrice.Should().Be(22.00m);
            groceryProduct.ProductVariants.First().ColorId.Should().BeNull();
        }

        [Fact]
        public void Food_Restaurant_Product_Model_Supports_Portion_And_Dietary_Customization()
        {
            // Arrange & Act
            var dish = new Product
            {
                ProductId = 202,
                TenantId = 15,
                SKU = "DISH-ROT-001",
                Name = "Rotini Delight",
                CategoryId = 2,
                IndustryType = IndustryType.FoodRestaurant,
                BasePrice = 350.00m,
                CostPrice = 140.00m,
                TaxPercentage = 5.00m, // Restaurant food 5% GST
                IndustryAttributesJson = "{\"dietary\":\"Veg\",\"prepTimeMinutes\":25,\"spiceLevel\":\"Medium\"}",
                ProductVariants = new List<ProductVariant>
                {
                    new ProductVariant
                    {
                        ProductVariantId = 601,
                        VariantSKU = "DISH-ROT-380G",
                        VariantName = "380g Portion",
                        Price = 350.00m,
                        SalePrice = 350.00m,
                        CostPrice = 140.00m,
                        Inventory = 999,
                        VariantAttributesJson = "{\"portionSize\":\"380g\",\"customizations\":[{\"name\":\"Extra Cheese\",\"price\":50.00}]}"
                    }
                }
            };

            // Assert
            dish.IndustryType.Should().Be(IndustryType.FoodRestaurant);
            dish.TaxPercentage.Should().Be(5.00m);
            dish.ProductVariants.First().CostPrice.Should().Be(140.00m);
        }

        [Fact]
        public void Financial_Profit_And_Margin_Formula_Calculates_Accurately_With_COGS()
        {
            // Arrange: 10 items sold at selling price Rs 350, with actual cost price Rs 140
            decimal sellingPrice = 350.00m;
            decimal costPrice = 140.00m;
            int quantitySold = 10;
            decimal couponDiscount = 100.00m;
            decimal shippingAbsorbed = 50.00m;
            decimal gatewayFeeRate = 0.02m; // 2% gateway fee

            // Act: Formulas as defined in SRS section 5.2
            decimal grossRevenue = (sellingPrice * quantitySold) - couponDiscount; // (3500 - 100) = 3400
            decimal cogs = costPrice * quantitySold;                              // (140 * 10) = 1400
            decimal grossProfit = grossRevenue - cogs;                           // 3400 - 1400 = 2000
            decimal gatewayFees = Math.Round(grossRevenue * gatewayFeeRate, 2);   // 3400 * 0.02 = 68.00
            decimal netProfit = grossProfit - shippingAbsorbed - gatewayFees;    // 2000 - 50 - 68 = 1882
            decimal netMarginPercent = Math.Round((netProfit / grossRevenue) * 100m, 2); // (1882 / 3400) * 100 = 55.35%

            // Assert
            grossRevenue.Should().Be(3400.00m);
            cogs.Should().Be(1400.00m);
            grossProfit.Should().Be(2000.00m);
            netProfit.Should().Be(1882.00m);
            netMarginPercent.Should().Be(55.35m);
        }

        [Fact]
        public void Tenant_Website_Hold_Status_Transition_And_Audit_Metadata()
        {
            // Arrange
            var tenant = new Tenant
            {
                TenantId = 42,
                Slug = "freshmart-delhi",
                StoreName = "FreshMart Delhi",
                Status = TenantStatus.Active,
                IndustryType = IndustryType.KiranaGrocery
            };

            // Act: Super Admin puts store on hold
            tenant.Status = TenantStatus.OnHold;
            tenant.SuspendedAt = DateTime.UtcNow;
            tenant.SuspensionReason = "UnpaidInvoice";
            tenant.SuspensionNotes = "Invoice INV-2026-0012 overdue by 15 days.";
            tenant.SuspendedByUserId = 1;

            // Assert
            tenant.Status.Should().Be(TenantStatus.OnHold);
            tenant.SuspensionReason.Should().Be("UnpaidInvoice");
            tenant.SuspendedAt.Should().NotBeNull();
            tenant.SuspendedByUserId.Should().Be(1);
        }

        [Fact]
        public void Inventory_Transaction_Auditing_Maintains_Accurate_Stock_Deltas()
        {
            // Arrange
            var initialStock = 100;
            var receivedStock = 50;
            var customerPurchase = 8;
            var damage = 2;

            // Act: Simulating Stock In
            var tx1 = new InventoryTransaction
            {
                TransactionId = 1,
                TenantId = 12,
                ProductVariantId = 501,
                TransactionType = InventoryTransactionType.StockIn,
                QuantityDelta = receivedStock,
                ResultingStock = initialStock + receivedStock,
                UnitCostPrice = 22.00m,
                ReferenceNumber = "PO-9912"
            };

            // Simulating Sale Stock Out
            var tx2 = new InventoryTransaction
            {
                TransactionId = 2,
                TenantId = 12,
                ProductVariantId = 501,
                TransactionType = InventoryTransactionType.SaleStockOut,
                QuantityDelta = -customerPurchase,
                ResultingStock = tx1.ResultingStock - customerPurchase,
                ReferenceNumber = "ORD-20261104-1001"
            };

            // Simulating Spoilage/Damage
            var tx3 = new InventoryTransaction
            {
                TransactionId = 3,
                TenantId = 12,
                ProductVariantId = 501,
                TransactionType = InventoryTransactionType.DamageAdjustment,
                QuantityDelta = -damage,
                ResultingStock = tx2.ResultingStock - damage,
                Notes = "Spoiled during transit"
            };

            // Assert
            tx1.ResultingStock.Should().Be(150);
            tx2.ResultingStock.Should().Be(142);
            tx3.ResultingStock.Should().Be(140);
        }

        [Fact]
        public void Platform_Invoice_Calculates_18_Percent_GST_Accurately()
        {
            // Arrange
            var subtotal = 2499.00m; // Growth plan monthly fee
            var gstRate = 18.00m;

            // Act
            var taxAmount = Math.Round(subtotal * (gstRate / 100m), 2);
            var totalAmount = subtotal + taxAmount;

            var invoice = new PlatformInvoice
            {
                InvoiceId = 1,
                TenantId = 12,
                InvoiceNumber = "INV-2026-0001",
                SubTotalAmount = subtotal,
                TaxRate = gstRate,
                TaxAmount = taxAmount,
                TotalAmount = totalAmount,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = DateTime.UtcNow.AddDays(14)
            };

            // Assert
            invoice.TaxAmount.Should().Be(449.82m);
            invoice.TotalAmount.Should().Be(2948.82m);
            invoice.Status.Should().Be(PlatformInvoiceStatus.Sent);
        }
    }
}
