using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Application.DTO;
using Application.Features.Invoices.Commands;
using Application.Features.Invoices.DTOs;
using Application.Features.Invoices.Queries;
using Application.Interfaces;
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
    public class Phase8SaaSInvoicingAndBillingTests
    {
        private (IServiceProvider sp, ApplicationDbContext db) CreateTestContext()
        {
            var services = new ServiceCollection();
            var dbName = "Phase8InvoicingDb_" + Guid.NewGuid().ToString("N");

            services.AddDbContext<ApplicationDbContext>(opts =>
                opts.UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));

            services.AddScoped<IApplicationDbcontext>(sp => sp.GetRequiredService<ApplicationDbContext>());

            var sp = services.BuildServiceProvider();
            var db = sp.GetRequiredService<ApplicationDbContext>();

            // Seed SuperAdmin User & Tenants
            db.Customer.Add(new Customer
            {
                Id = 1,
                Email = "superadmin@dukaanonline.com",
                UserName = "superadmin@dukaanonline.com",
                FirstName = "Super",
                LastName = "Admin",
                Address = "DukaanOnline Platform Headquarters, Cyber City, Gurugram"
            });

            db.Tenants.AddRange(
                new Tenant
                {
                    TenantId = 1,
                    StoreName = "Kirana Store",
                    Slug = "kirana-store",
                    Status = TenantStatus.Active
                },
                new Tenant
                {
                    TenantId = 2,
                    StoreName = "Fashor Boutique",
                    Slug = "fashor-boutique",
                    Status = TenantStatus.Active
                }
            );

            db.SaveChanges();
            return (sp, db);
        }

        [Fact]
        public async Task InvoicingEngine_Should_Calculate_18Percent_GST_Accurately()
        {
            // Arrange
            var (_, db) = CreateTestContext();
            var handler = new CreatePlatformInvoiceCommandHandler(db);

            var request = new CreatePlatformInvoiceRequest
            {
                TenantId = 1,
                BillingPeriodStart = DateTime.UtcNow.AddMonths(-1),
                BillingPeriodEnd = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(15),
                Items = new List<CreatePlatformInvoiceItemRequest>
                {
                    new() { Description = "Starter SaaS Subscription", Quantity = 1, UnitPrice = 999.00m },
                    new() { Description = "Custom Domain Add-on", Quantity = 1, UnitPrice = 500.00m }
                }
            };

            var command = new CreatePlatformInvoiceCommand(request, currentUserId: 1);

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Success.Should().BeTrue();
            result.Content.Should().NotBeNull();

            var invoice = result.Content!;
            invoice.SubTotalAmount.Should().Be(1499.00m, "999 + 500 = 1499");
            invoice.TaxRate.Should().Be(18.00m, "Mandatory 18% GST");
            invoice.TaxAmount.Should().Be(269.82m, "1499 * 0.18 = 269.82");
            invoice.TotalAmount.Should().Be(1768.82m, "1499 + 269.82 = 1768.82");
            invoice.Status.Should().Be("Sent");
            invoice.Items.Should().HaveCount(2);
            invoice.InvoiceNumber.Should().StartWith("INV-");
        }

        [Fact]
        public void WebhookSignature_Verification_Should_Validate_Correct_HMACSHA256()
        {
            // Arrange
            const string apiKey = "rzp_test_PlatformKey123";
            const string apiSecret = "sec_test_Secret456";
            const string webhookSecret = "whsec_DukaanOnline789";

            var inMemorySettings = new Dictionary<string, string>
            {
                ["Razorpay:ApiKey"] = apiKey,
                ["Razorpay:ApiSecret"] = apiSecret,
                ["Razorpay:WebhookSecret"] = webhookSecret,
                ["Razorpay:Currency"] = "INR"
            };

            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings!)
                .Build();

            var razorpayService = new RazorPayService(configuration);

            const string payload = "{\"event\":\"payment.captured\",\"payload\":{\"payment\":{\"entity\":{\"id\":\"pay_12345\"}}}}";
            var expectedHash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(webhookSecret), Encoding.UTF8.GetBytes(payload));
            var validSignature = Convert.ToHexString(expectedHash).ToLowerInvariant();

            // Act
            bool isValid = razorpayService.VerifyWebhookSignature(payload, validSignature);

            // Assert
            isValid.Should().BeTrue("Valid HMAC-SHA256 signature must be verified as true.");
        }

        [Fact]
        public void WebhookSignature_Verification_Should_Reject_Tampered_Payload_Or_Signature()
        {
            // Arrange
            const string apiKey = "rzp_test_PlatformKey123";
            const string apiSecret = "sec_test_Secret456";
            const string webhookSecret = "whsec_DukaanOnline789";

            var inMemorySettings = new Dictionary<string, string>
            {
                ["Razorpay:ApiKey"] = apiKey,
                ["Razorpay:ApiSecret"] = apiSecret,
                ["Razorpay:WebhookSecret"] = webhookSecret,
                ["Razorpay:Currency"] = "INR"
            };

            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings!)
                .Build();

            var razorpayService = new RazorPayService(configuration);

            const string payload = "{\"event\":\"payment.captured\",\"amount\":117882}";
            var expectedHash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(webhookSecret), Encoding.UTF8.GetBytes(payload));
            var validSignature = Convert.ToHexString(expectedHash).ToLowerInvariant();

            // Act & Assert 1: Tampered payload
            bool isTamperedPayloadValid = razorpayService.VerifyWebhookSignature(payload + " ", validSignature);
            isTamperedPayloadValid.Should().BeFalse("Tampered body payload must fail verification.");

            // Act & Assert 2: Corrupted signature
            bool isCorruptedSigValid = razorpayService.VerifyWebhookSignature(payload, "deadbeef1234567890abcdef");
            isCorruptedSigValid.Should().BeFalse("Invalid signature hex must fail verification.");

            // Act & Assert 3: Empty inputs
            razorpayService.VerifyWebhookSignature("", validSignature).Should().BeFalse();
            razorpayService.VerifyWebhookSignature(payload, "").Should().BeFalse();
        }

        [Fact]
        public async Task ProcessInvoicePayment_Should_Be_Idempotent_And_Prevent_Duplicate_Processing()
        {
            // Arrange
            var (_, db) = CreateTestContext();

            var invoice = new PlatformInvoice
            {
                TenantId = 1,
                InvoiceNumber = "INV-2026-TEST-001",
                SubTotalAmount = 1000m,
                TaxRate = 18m,
                TaxAmount = 180m,
                TotalAmount = 1180m,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = DateTime.UtcNow.AddDays(10),
                CreatedAt = DateTime.UtcNow
            };
            db.PlatformInvoices.Add(invoice);
            await db.SaveChangesAsync();

            var handler = new ProcessInvoicePaymentCommandHandler(db);
            var command = new ProcessInvoicePaymentCommand(
                invoiceId: invoice.InvoiceId,
                razorpayPaymentId: "pay_test_9988",
                razorpayOrderId: "order_test_7766",
                currentUserId: 1);

            // Act 1: First payment attempt
            var firstResult = await handler.Handle(command, CancellationToken.None);

            // Assert 1
            firstResult.Success.Should().BeTrue();
            firstResult.Content!.Status.Should().Be("Paid");
            firstResult.Content.PaidAt.Should().NotBeNull();
            var originalPaidAt = firstResult.Content.PaidAt;

            var auditLogsCount = await db.TenantAuditLogs.CountAsync(a => a.TenantId == 1 && a.Action == "INVOICE_PAID");
            auditLogsCount.Should().Be(1);

            // Act 2: Webhook redelivery / duplicate call (Idempotency check)
            var secondResult = await handler.Handle(command, CancellationToken.None);

            // Assert 2
            secondResult.Success.Should().BeTrue("Duplicate calls must succeed idempotently without error.");
            secondResult.Message.Should().Contain("already recorded as Paid");
            secondResult.Content!.Status.Should().Be("Paid");
            secondResult.Content.PaidAt.Should().Be(originalPaidAt, "PaidAt timestamp should not be mutated on duplicate webhook.");

            var finalAuditLogsCount = await db.TenantAuditLogs.CountAsync(a => a.TenantId == 1 && a.Action == "INVOICE_PAID");
            finalAuditLogsCount.Should().Be(1, "No duplicate audit logs should be generated for idempotent payment retries.");
        }

        [Fact]
        public async Task MarkOverdueInvoices_Should_Transition_PastDue_Sent_Invoices_To_Overdue()
        {
            // Arrange
            var (_, db) = CreateTestContext();

            // Invoice 1: Past-due & Sent -> Should become Overdue
            var pastDueSent = new PlatformInvoice
            {
                TenantId = 1,
                InvoiceNumber = "INV-PAST-DUE-01",
                TotalAmount = 1000m,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = DateTime.UtcNow.AddDays(-5),
                CreatedAt = DateTime.UtcNow.AddDays(-20)
            };

            // Invoice 2: Already Paid & DueDate was in past -> Should stay Paid!
            var pastDuePaid = new PlatformInvoice
            {
                TenantId = 1,
                InvoiceNumber = "INV-PAST-PAID-02",
                TotalAmount = 1000m,
                Status = PlatformInvoiceStatus.Paid,
                DueDate = DateTime.UtcNow.AddDays(-5),
                PaidAt = DateTime.UtcNow.AddDays(-6),
                CreatedAt = DateTime.UtcNow.AddDays(-20)
            };

            // Invoice 3: Future due date & Sent -> Should stay Sent!
            var futureDueSent = new PlatformInvoice
            {
                TenantId = 1,
                InvoiceNumber = "INV-FUTURE-03",
                TotalAmount = 1000m,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = DateTime.UtcNow.AddDays(10),
                CreatedAt = DateTime.UtcNow
            };

            db.PlatformInvoices.AddRange(pastDueSent, pastDuePaid, futureDueSent);
            await db.SaveChangesAsync();

            var handler = new MarkOverdueInvoicesCommandHandler(db);

            // Act
            var result = await handler.Handle(new MarkOverdueInvoicesCommand(currentUserId: 1), CancellationToken.None);

            // Assert
            result.Success.Should().BeTrue();
            result.Content.Should().Be(1, "Only 1 invoice was past-due and in Sent status.");

            var reloadedInv1 = await db.PlatformInvoices.FirstAsync(i => i.InvoiceNumber == "INV-PAST-DUE-01");
            reloadedInv1.Status.Should().Be(PlatformInvoiceStatus.Overdue);

            var reloadedInv2 = await db.PlatformInvoices.FirstAsync(i => i.InvoiceNumber == "INV-PAST-PAID-02");
            reloadedInv2.Status.Should().Be(PlatformInvoiceStatus.Paid);

            var reloadedInv3 = await db.PlatformInvoices.FirstAsync(i => i.InvoiceNumber == "INV-FUTURE-03");
            reloadedInv3.Status.Should().Be(PlatformInvoiceStatus.Sent);
        }

        [Fact]
        public async Task TenantIsolation_Should_Restrict_Non_SuperAdmin_To_Own_Invoices()
        {
            // Arrange
            var (_, db) = CreateTestContext();

            var invTenant1 = new PlatformInvoice
            {
                TenantId = 1,
                InvoiceNumber = "INV-T1-001",
                TotalAmount = 999m,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = DateTime.UtcNow.AddDays(10)
            };

            var invTenant2 = new PlatformInvoice
            {
                TenantId = 2,
                InvoiceNumber = "INV-T2-002",
                TotalAmount = 1999m,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = DateTime.UtcNow.AddDays(10)
            };

            db.PlatformInvoices.AddRange(invTenant1, invTenant2);
            await db.SaveChangesAsync();

            var handler = new GetPlatformInvoicesQueryHandler(db);

            // Act: Merchant of Tenant 1 queries invoices
            var query = new GetPlatformInvoicesQuery(
                tenantId: null,
                isSuperAdmin: false,
                requestingTenantId: 1);

            var result = await handler.Handle(query, CancellationToken.None);

            // Assert
            result.Success.Should().BeTrue();
            result.Content.Should().HaveCount(1);
            result.Content!.All(i => i.TenantId == 1).Should().BeTrue("Seller must only see Tenant 1 invoices.");
            result.Content.Any(i => i.InvoiceNumber == "INV-T2-002").Should().BeFalse("Cross-tenant invoice must be isolated and hidden.");
        }

        [Fact]
        public async Task SuperAdmin_Can_Query_All_Invoices_Across_All_Tenants()
        {
            // Arrange
            var (_, db) = CreateTestContext();

            var invTenant1 = new PlatformInvoice
            {
                TenantId = 1,
                InvoiceNumber = "INV-T1-100",
                TotalAmount = 999m,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = DateTime.UtcNow.AddDays(10)
            };

            var invTenant2 = new PlatformInvoice
            {
                TenantId = 2,
                InvoiceNumber = "INV-T2-200",
                TotalAmount = 1999m,
                Status = PlatformInvoiceStatus.Sent,
                DueDate = DateTime.UtcNow.AddDays(10)
            };

            db.PlatformInvoices.AddRange(invTenant1, invTenant2);
            await db.SaveChangesAsync();

            var handler = new GetPlatformInvoicesQueryHandler(db);

            // Act: SuperAdmin queries all platform invoices
            var query = new GetPlatformInvoicesQuery(
                tenantId: null,
                isSuperAdmin: true);

            var result = await handler.Handle(query, CancellationToken.None);

            // Assert
            result.Success.Should().BeTrue();
            result.Content.Should().HaveCount(2, "SuperAdmin must be able to view all platform invoices across all merchants.");
            result.Content!.Select(i => i.InvoiceNumber).Should().Contain(new[] { "INV-T1-100", "INV-T2-200" });
        }
    }
}
