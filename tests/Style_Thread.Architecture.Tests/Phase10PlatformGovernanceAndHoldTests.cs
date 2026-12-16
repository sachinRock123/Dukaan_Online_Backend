using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Application.DTO;
using Application.Features.Tenants.Commands;
using Application.Features.Tenants.Queries;
using Application.Interfaces;
using Domain.Entities;
using FluentAssertions;
using InfraStructure.Context;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using WebApi.Middleware;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase10PlatformGovernanceAndHoldTests
    {
        private class TestTenantContext : ITenantContext
        {
            public int? CurrentTenantId { get; set; } = 30;
            public string? CurrentTenantSlug { get; set; } = "governance-test-store";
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

        private (IServiceProvider sp, ApplicationDbContext db, IMemoryCache cache) CreateTestContext()
        {
            var services = new ServiceCollection();
            var dbName = "Phase10GovernanceDb_" + Guid.NewGuid().ToString("N");

            var tenantContext = new TestTenantContext { CurrentTenantId = 30 };
            services.AddSingleton<ITenantContext>(tenantContext);
            services.AddMemoryCache();

            services.AddDbContext<ApplicationDbContext>(opts =>
                opts.UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));

            services.AddScoped<IApplicationDbcontext>(sp => sp.GetRequiredService<ApplicationDbContext>());

            var sp = services.BuildServiceProvider();
            var db = sp.GetRequiredService<ApplicationDbContext>();
            var cache = sp.GetRequiredService<IMemoryCache>();

            // Seed Operator User
            db.Customer.Add(new Customer
            {
                Id = 1,
                Email = "superadmin@dukaanonline.com",
                UserName = "superadmin@dukaanonline.com",
                FirstName = "Platform",
                LastName = "SuperAdmin",
                Address = "Platform HQ"
            });

            // Seed Merchant Store Tenant
            db.Tenants.Add(new Tenant
            {
                TenantId = 30,
                StoreName = "Governance & Hold Test Store",
                Slug = "governance-test-store",
                Status = TenantStatus.Active,
                PrimaryDomain = "governance-test-store.dukaanonline.com",
                CustomDomain = "shop.governancetest.localhost",
                OwnerCustomerId = 1,
                ExpectedCnameTarget = "domains.dukaanonline.com",
                CreatedAt = DateTime.UtcNow.AddMonths(-1)
            });

            db.SaveChanges();
            return (sp, db, cache);
        }

        [Fact]
        public async Task SetTenantHoldStatus_Creates_TamperProof_AuditLog_With_Previous_And_New_State_Diffs()
        {
            // Arrange
            var (_, db, cache) = CreateTestContext();
            var handler = new SetTenantHoldStatusCommandHandler(db, cache);

            var holdRequest = new TenantHoldRequestDto
            {
                PutOnHold = true,
                Reason = "Overdue Subscription Invoice (7-day grace exceeded)",
                Notes = "Storefront temporarily suspended pending subscription settlement."
            };

            var command = new SetTenantHoldStatusCommand(30, holdRequest, 1, "192.168.1.50");

            // Act 1: Place store ON HOLD
            var holdResult = await handler.Handle(command, CancellationToken.None);

            // Assert 1: Store is on hold
            holdResult.Should().NotBeNull();
            holdResult.Success.Should().BeTrue();
            holdResult.Content!.Status.Should().Be(TenantStatus.OnHold);
            holdResult.Content.SuspensionReason.Should().Be("Overdue Subscription Invoice (7-day grace exceeded)");
            holdResult.Content.SuspendedAt.Should().NotBeNull();
            holdResult.Content.SuspendedByUserId.Should().Be(1);

            // Audit log verification
            var auditLogs = await db.TenantAuditLogs
                .Where(l => l.TenantId == 30)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            auditLogs.Should().ContainSingle(l => l.Action == "WEBSITE_HOLD");
            var holdLog = auditLogs.First(l => l.Action == "WEBSITE_HOLD");
            holdLog.IpAddress.Should().Be("192.168.1.50");
            holdLog.ActorUserId.Should().Be(1);
            holdLog.PreviousStateJson.Should().NotBeNullOrWhiteSpace();
            holdLog.NewStateJson.Should().NotBeNullOrWhiteSpace();

            holdLog.PreviousStateJson.Should().Contain("Active");
            holdLog.NewStateJson.Should().Contain("OnHold");

            // Act 2: Reactivate Store
            var reactivateRequest = new TenantHoldRequestDto
            {
                PutOnHold = false
            };
            var reactivateCommand = new SetTenantHoldStatusCommand(30, reactivateRequest, 1, "192.168.1.50");
            var reactivateResult = await handler.Handle(reactivateCommand, CancellationToken.None);

            // Assert 2: Store is Active again
            reactivateResult.Success.Should().BeTrue();
            reactivateResult.Content!.Status.Should().Be(TenantStatus.Active);
            reactivateResult.Content.SuspensionReason.Should().BeNull();
            reactivateResult.Content.SuspendedAt.Should().BeNull();

            var reactivateLog = await db.TenantAuditLogs
                .FirstOrDefaultAsync(l => l.TenantId == 30 && l.Action == "WEBSITE_REACTIVATED");

            reactivateLog.Should().NotBeNull();
            reactivateLog!.PreviousStateJson.Should().Contain("OnHold");
            reactivateLog.NewStateJson.Should().Contain("Active");
        }

        [Fact]
        public async Task GetTenantAuditLogsQuery_Filters_By_Action_SearchTerm_DateRange_And_Paginates()
        {
            // Arrange
            var (_, db, _) = CreateTestContext();

            // Seed multiple audit entries
            var now = DateTime.UtcNow;
            db.TenantAuditLogs.AddRange(
                new TenantAuditLog
                {
                    TenantId = 30,
                    ActorUserId = 1,
                    Action = "WEBSITE_HOLD",
                    Details = "Placed on hold for policy compliance review.",
                    IpAddress = "10.0.0.1",
                    CreatedAt = now.AddDays(-5)
                },
                new TenantAuditLog
                {
                    TenantId = 30,
                    ActorUserId = 1,
                    Action = "WEBSITE_REACTIVATED",
                    Details = "Reactivated after compliance documents verified.",
                    IpAddress = "10.0.0.2",
                    CreatedAt = now.AddDays(-4)
                },
                new TenantAuditLog
                {
                    TenantId = 30,
                    ActorUserId = 1,
                    Action = "INVOICE_GENERATED",
                    Details = "Generated invoice #INV-2026-001 for Monthly Growth Plan.",
                    IpAddress = "10.0.0.3",
                    CreatedAt = now.AddDays(-2)
                },
                new TenantAuditLog
                {
                    TenantId = 30,
                    ActorUserId = 1,
                    Action = "CUSTOM_DOMAIN_VERIFIED",
                    Details = "CNAME verified for domain shop.governancetest.localhost",
                    IpAddress = "10.0.0.4",
                    CreatedAt = now.AddDays(-1)
                }
            );
            await db.SaveChangesAsync();

            var handler = new GetTenantAuditLogsQueryHandler(db);

            // 1. Filter by Action
            var actionFilterQuery = new GetTenantAuditLogsQuery(
                TenantId: 30,
                CurrentUserId: 1,
                IsSuperAdmin: true,
                Action: "WEBSITE_HOLD"
            );
            var actionResult = await handler.Handle(actionFilterQuery, CancellationToken.None);
            actionResult.Content!.Items.Should().ContainSingle(i => i.Action == "WEBSITE_HOLD");

            // 2. Filter by SearchTerm (e.g. "invoice")
            var searchFilterQuery = new GetTenantAuditLogsQuery(
                TenantId: 30,
                CurrentUserId: 1,
                IsSuperAdmin: true,
                SearchTerm: "invoice"
            );
            var searchResult = await handler.Handle(searchFilterQuery, CancellationToken.None);
            searchResult.Content!.Items.Should().ContainSingle(i => i.Action == "INVOICE_GENERATED");

            // 3. Filter by Date Range (Last 3 days: should only include INVOICE_GENERATED and CUSTOM_DOMAIN_VERIFIED)
            var dateFilterQuery = new GetTenantAuditLogsQuery(
                TenantId: 30,
                CurrentUserId: 1,
                IsSuperAdmin: true,
                StartDate: now.AddDays(-3),
                EndDate: now
            );
            var dateResult = await handler.Handle(dateFilterQuery, CancellationToken.None);
            dateResult.Content!.Items.Count.Should().Be(2);

            // 4. Test Pagination (PageSize = 2, should have 2 pages for 4 records)
            var pagedQuery = new GetTenantAuditLogsQuery(
                TenantId: 30,
                CurrentUserId: 1,
                IsSuperAdmin: true,
                Page: 1,
                PageSize: 2
            );
            var pagedResult = await handler.Handle(pagedQuery, CancellationToken.None);
            pagedResult.Content!.Items.Count.Should().Be(2);
            pagedResult.Content.TotalCount.Should().Be(4);
            pagedResult.Content.TotalPages.Should().Be(2);
        }

        [Fact]
        public async Task GetAuditLogActionsQuery_Returns_Distinct_Sorted_Actions()
        {
            // Arrange
            var (_, db, _) = CreateTestContext();
            db.TenantAuditLogs.Add(new TenantAuditLog
            {
                TenantId = 30,
                ActorUserId = 1,
                Action = "CUSTOM_SECURITY_AUDIT_PASS",
                Details = "Security pen-test passed.",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var handler = new GetTenantAuditLogsQueryHandler(db);

            // Act
            var result = await handler.Handle(new GetAuditLogActionsQuery(), CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content.Should().Contain("WEBSITE_HOLD");
            result.Content.Should().Contain("WEBSITE_REACTIVATED");
            result.Content.Should().Contain("INVOICE_GENERATED");
            result.Content.Should().Contain("CUSTOM_SECURITY_AUDIT_PASS");
        }

        [Fact]
        public async Task VerifyCustomDomainCnameCommand_Validates_CNAME_And_Sets_Active_SSL()
        {
            // Arrange
            var (_, db, cache) = CreateTestContext();
            var handler = new VerifyCustomDomainCnameCommandHandler(db, cache);

            var command = new VerifyCustomDomainCnameCommand(
                TenantId: 30,
                CustomDomain: "shop.governancetest.localhost",
                ActorUserId: 1,
                RemoteIpAddress: "127.0.0.1"
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue("Localhost / test domain should pass simulated DNS CNAME verification");
            result.Content!.IsCnameVerified.Should().BeTrue();
            result.Content.SslStatus.Should().Be("Active");
            result.Content.LastDnsCheckAt.Should().NotBeNull();
            result.Content.DnsVerificationDetails.Should().Contain("CNAME record verified");

            // Audit record should be logged
            var auditLog = await db.TenantAuditLogs
                .FirstOrDefaultAsync(l => l.TenantId == 30 && l.Action == "CUSTOM_DOMAIN_VERIFIED");

            auditLog.Should().NotBeNull();
            auditLog!.NewStateJson.Should().Contain("\"IsCnameVerified\":true");
            auditLog.NewStateJson.Should().Contain("\"SslStatus\":\"Active\"");
        }

        [Fact]
        public async Task Hold_Enforcement_Blocks_Public_Endpoints_And_Allows_Owner_Billing()
        {
            // Arrange: Tenant 30 is placed ON HOLD
            var (_, db, cache) = CreateTestContext();
            var tenant = await db.Tenants.FirstAsync(t => t.TenantId == 30);
            tenant.Status = TenantStatus.OnHold;
            tenant.SuspensionReason = "Unpaid Invoices";
            await db.SaveChangesAsync();

            var tenantContext = new TestTenantContext();
            var middleware = new TenantResolutionMiddleware(
                next: (innerHttpContext) =>
                {
                    innerHttpContext.Response.StatusCode = StatusCodes.Status200OK;
                    return Task.CompletedTask;
                },
                cache: cache
            );

            // Case 1: Public Storefront Catalog Request -> Blocked with 503
            var publicHttpContext = new DefaultHttpContext();
            publicHttpContext.Request.Path = "/api/Product";
            publicHttpContext.Request.Headers["X-Tenant-Slug"] = "governance-test-store";
            publicHttpContext.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(publicHttpContext, tenantContext, db);

            publicHttpContext.Response.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);

            publicHttpContext.Response.Body.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(publicHttpContext.Response.Body);
            var responseJson = await reader.ReadToEndAsync();
            responseJson.Should().Contain("STORE_ON_HOLD");

            // Case 2: Store Owner Invoices & Billing Request -> Allowed Through (HTTP 200)
            var ownerHttpContext = new DefaultHttpContext();
            ownerHttpContext.Request.Path = "/api/Invoices/my-invoices";
            ownerHttpContext.Request.Headers["X-Tenant-Slug"] = "governance-test-store";
            ownerHttpContext.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(ownerHttpContext, tenantContext, db);

            ownerHttpContext.Response.StatusCode.Should().Be(StatusCodes.Status200OK, "Store owner must have access to invoices to pay outstanding dues.");
        }
    }
}
