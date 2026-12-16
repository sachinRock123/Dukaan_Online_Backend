using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Application.DTO;
using Application.DTO.Payment;
using Application.Features.CartFeature.Commands;
using Application.Features.Cart.DTOs;
using Application.Features.CartFeature.Queries;
using Application.Features.CustomerAddresses.Commands;
using Application.Features.CustomerAddresses.Mappers;
using Application.Features.CustomerAddresses.Queries;
using Application.Features.Handlers.CartHandler;
using Application.Features.Orders.Commands;
using Application.Features.Orders.DTOs;
using Application.Interfaces;
using Application.Interfaces.IEmailService;
using Application.Interfaces.IRepository;
using Domain.Entities;
using FluentAssertions;
using InfraStructure.Context;
using InfraStructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Application.DTO.Auth;

namespace Style_Thread.Architecture.Tests
{
    public class Phase7CustomerShoppingAndCheckoutTests
    {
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

        private (IServiceProvider sp, ApplicationDbContext db) CreateTestContext()
        {
            var services = new ServiceCollection();
            var dbName = "Phase7ShoppingDb_" + Guid.NewGuid().ToString("N");

            services.AddDbContext<ApplicationDbContext>(opts =>
                opts.UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));

            services.AddScoped<IApplicationDbcontext>(sp => sp.GetRequiredService<ApplicationDbContext>());

            var sp = services.BuildServiceProvider();
            var db = sp.GetRequiredService<ApplicationDbContext>();

            return (sp, db);
        }

        [Fact]
        public async Task Guest_Cannot_Create_Order_Without_Valid_CustomerId()
        {
            var (_, db) = CreateTestContext();
            var fakeEmail = new FakeEmailService();
            var orderHandler = new CreateOrderCommandHandler(db, fakeEmail);

            // Attempting to place order with customerId = 0 or mismatched
            var guestCommand = new CreateOrderCommand(0, new CreateOrderRequest
            {
                CustomerId = 999, // Mismatch / unauthorized
                Total = 500m,
                Subtotal = 500m,
                Items = new List<CreateOrderItemRequest>
                {
                    new CreateOrderItemRequest { ProductId = 1, Quantity = 1, Price = 500m }
                }
            });

            var result = await orderHandler.Handle(guestCommand, CancellationToken.None);

            result.Success.Should().BeFalse();
            result.Message.Should().Contain("Forbidden");
        }

        [Fact]
        public void Razorpay_VerifyPaymentSignature_Succeeds_For_Valid_Hmac()
        {
            const string apiKey = "rzp_test_dukaanonline";
            const string apiSecret = "secret_key_1234567890abcdef";

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Razorpay:ApiKey"] = apiKey,
                    ["Razorpay:ApiSecret"] = apiSecret,
                    ["Razorpay:Currency"] = "INR"
                })
                .Build();

            var razorpayService = new RazorPayService(config);

            const string orderId = "order_O1A2B3C4D5";
            const string paymentId = "pay_P9X8Y7Z6W5";

            // Compute authoritative expected HMAC signature
            var payload = $"{orderId}|{paymentId}";
            var expectedHashBytes = HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(apiSecret),
                Encoding.UTF8.GetBytes(payload));
            var validSignatureHex = Convert.ToHexString(expectedHashBytes).ToLowerInvariant();

            var request = new RazorpayPaymentVerificationRequestDTO
            {
                RazorpayOrderId = orderId,
                RazorpayPaymentId = paymentId,
                RazorpaySignature = validSignatureHex
            };

            var isValid = razorpayService.VerifyPaymentSignature(request);

            isValid.Should().BeTrue("Authentic HMAC SHA-256 signature must be verified successfully");
        }

        [Fact]
        public void Razorpay_VerifyPaymentSignature_Fails_For_Tampered_Signature()
        {
            const string apiKey = "rzp_test_dukaanonline";
            const string apiSecret = "secret_key_1234567890abcdef";

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Razorpay:ApiKey"] = apiKey,
                    ["Razorpay:ApiSecret"] = apiSecret,
                    ["Razorpay:Currency"] = "INR"
                })
                .Build();

            var razorpayService = new RazorPayService(config);

            var tamperedRequest = new RazorpayPaymentVerificationRequestDTO
            {
                RazorpayOrderId = "order_O1A2B3C4D5",
                RazorpayPaymentId = "pay_P9X8Y7Z6W5",
                RazorpaySignature = "00112233445566778899aabbccddeeff00112233445566778899aabbccddeeff" // Fake signature
            };

            var isValid = razorpayService.VerifyPaymentSignature(tamperedRequest);

            isValid.Should().BeFalse("Tampered or forged signature must be rejected");
        }

        [Fact]
        public async Task ValidateCartCheckout_Detects_Insufficient_Inventory()
        {
            var (_, db) = CreateTestContext();

            // Seed product with inventory = 2
            var product = new Product
            {
                ProductId = 10,
                TenantId = 1,
                Name = "Basmati Rice 5kg",
                SKU = "RICE-5KG",
                BasePrice = 650m,
                CostPrice = 450m
            };
            db.Product.Add(product);

            var variant = new ProductVariant
            {
                ProductVariantId = 100,
                ProductId = 10,
                Price = 650m,
                CostPrice = 450m,
                Inventory = 2 // Only 2 units left
            };
            db.ProductVariants.Add(variant);

            // Customer cart requests 5 units (exceeding stock)
            var cartItem = new Cart
            {
                CartId = 1,
                CustomerId = 7,
                ProductId = 10,
                Quantity = 5
            };
            db.Cart.Add(cartItem);
            await db.SaveChangesAsync();

            var handler = new ValidateCartCheckoutHandler(db);
            var query = new ValidateCartCheckoutQuery(7);

            var result = await handler.Handle(query, CancellationToken.None);

            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content.Should().NotBeNull();
            result.Content!.IsValid.Should().BeFalse();
            result.Content.Items.Should().Contain(item => item.ProductId == 10 && !item.IsAvailable);
            result.Content.Message.Should().Contain("Only 2 available");
        }

        [Fact]
        public async Task ValidateCartCheckout_Succeeds_When_All_Items_Are_In_Stock()
        {
            var (_, db) = CreateTestContext();

            var product = new Product
            {
                ProductId = 20,
                TenantId = 1,
                Name = "Cold Pressed Mustard Oil 1L",
                SKU = "OIL-MST-01",
                BasePrice = 220m,
                CostPrice = 160m
            };
            db.Product.Add(product);

            var variant = new ProductVariant
            {
                ProductVariantId = 200,
                ProductId = 20,
                Price = 220m,
                CostPrice = 160m,
                Inventory = 50 // Plenty of stock
            };
            db.ProductVariants.Add(variant);

            var cartItem = new Cart
            {
                CartId = 2,
                CustomerId = 8,
                ProductId = 20,
                Quantity = 2
            };
            db.Cart.Add(cartItem);
            await db.SaveChangesAsync();

            var handler = new ValidateCartCheckoutHandler(db);
            var query = new ValidateCartCheckoutQuery(8);

            var result = await handler.Handle(query, CancellationToken.None);

            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content.Should().NotBeNull();
            result.Content!.IsValid.Should().BeTrue();
            result.Content.Items.Should().OnlyContain(item => item.IsAvailable);
        }

        [Fact]
        public async Task CreateCustomerAddress_Sets_First_Address_As_Default_And_Validates_Fields()
        {
            var (_, db) = CreateTestContext();
            var handler = new CreateCustomerAddressCommandHandler(db);

            var addressDto = new CustomerAddressDto
            {
                CustomerAddressId = 0,
                CustomerId = 15,
                FullName = "Rahul Sharma",
                Phone = "9876543210", // 10 digits
                Pincode = "560001",   // 6 digits Bengaluru
                Locality = "MG Road",
                AddressLine1 = "#42, 3rd Cross",
                City = "Bengaluru",
                State = "Karnataka",
                LocationTypeTag = "HOME",
                IsDefault = false // First address should automatically become default
            };

            var cmd = new CreateCustomerAddressCommand(15, addressDto);
            var result = await handler.Handle(cmd, CancellationToken.None);

            result.Success.Should().BeTrue();
            result.Content.Should().NotBeNull();
            result.Content!.IsDefault.Should().BeTrue("First address must automatically be marked as default");
            result.Content.City.Should().Be("Bengaluru");
            result.Content.Pincode.Should().Be("560001");

            // Verify database entry
            var saved = await db.CustomerAddresses.FirstOrDefaultAsync(a => a.CustomerId == 15);
            saved.Should().NotBeNull();
            saved!.FullName.Should().Be("Rahul Sharma");
            saved.IsDefault.Should().BeTrue();
        }
    }
}
