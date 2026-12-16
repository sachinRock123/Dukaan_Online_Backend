using Application.DTO;
using Application.Features.DemoBookings.Commands;
using Application.Features.Tenants.Commands;
using Domain.Entities;
using FluentAssertions;
using InfraStructure.Context;
using InfraStructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using WebApi.Middleware;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase3SuperAdminControlTests
    {
        private ApplicationDbContext CreateInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task SetTenantHoldStatus_Puts_Store_OnHold_And_Records_AuditLog()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();

            var tenant = new Tenant
            {
                TenantId = 50,
                Slug = "patel-grocery",
                StoreName = "Patel Grocery",
                IndustryType = IndustryType.KiranaGrocery,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.Tenants.AddAsync(tenant);
            await dbContext.SaveChangesAsync();

            var handler = new SetTenantHoldStatusCommandHandler(dbContext);
            var command = new SetTenantHoldStatusCommand(
                50,
                new TenantHoldRequestDto
                {
                    PutOnHold = true,
                    Reason = "Outstanding Platform Subscription Invoice",
                    Notes = "Grace period of 15 days expired on 01-Nov-2026."
                },
                AdminUserId: 1,
                RemoteIpAddress: "127.0.0.1"
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content!.Status.Should().Be(TenantStatus.OnHold);
            result.Content.SuspensionReason.Should().Be("Outstanding Platform Subscription Invoice");

            var updated = await dbContext.Tenants.FindAsync(50);
            updated!.Status.Should().Be(TenantStatus.OnHold);
            updated.SuspensionReason.Should().Be("Outstanding Platform Subscription Invoice");
            updated.SuspensionNotes.Should().Contain("Grace period");
            updated.SuspendedAt.Should().NotBeNull();

            // Verify Audit Log
            var log = await dbContext.TenantAuditLogs.FirstOrDefaultAsync(l => l.TenantId == 50);
            log.Should().NotBeNull();
            log!.Action.Should().Be("WEBSITE_HOLD");
            log.ActorUserId.Should().Be(1);
            log.Details.Should().Contain("Outstanding Platform Subscription Invoice");
        }

        [Fact]
        public async Task SetTenantHoldStatus_Reactivates_Store_From_Hold()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();

            var tenant = new Tenant
            {
                TenantId = 51,
                Slug = "spicy-bites",
                StoreName = "Spicy Bites Bistro",
                IndustryType = IndustryType.FoodRestaurant,
                Status = TenantStatus.OnHold,
                SuspendedAt = DateTime.UtcNow.AddDays(-2),
                SuspensionReason = "Pending Business Verification",
                SuspendedByUserId = 1,
                CreatedAt = DateTime.UtcNow.AddDays(-30)
            };

            await dbContext.Tenants.AddAsync(tenant);
            await dbContext.SaveChangesAsync();

            var handler = new SetTenantHoldStatusCommandHandler(dbContext);
            var command = new SetTenantHoldStatusCommand(
                51,
                new TenantHoldRequestDto
                {
                    PutOnHold = false
                },
                AdminUserId: 1,
                RemoteIpAddress: "127.0.0.1"
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content!.Status.Should().Be(TenantStatus.Active);

            var updated = await dbContext.Tenants.FindAsync(51);
            updated!.Status.Should().Be(TenantStatus.Active);
            updated.SuspendedAt.Should().BeNull();
            updated.SuspensionReason.Should().BeNull();

            // Verify Audit Log
            var log = await dbContext.TenantAuditLogs.OrderByDescending(l => l.CreatedAt).FirstOrDefaultAsync(l => l.TenantId == 51);
            log.Should().NotBeNull();
            log!.Action.Should().Be("WEBSITE_REACTIVATED");
        }

        [Fact]
        public async Task ApproveStoreRequest_Assigns_Kirana_Industry_And_Seeds_Starter_Categories()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();

            var storeRequest = new StoreRequest
            {
                StoreRequestId = 301,
                ReferenceNumber = "APP-20261104-KIR1",
                BusinessName = "Sharma Super Kirana",
                StoreName = "Sharma Super Kirana",
                BusinessCategory = "Kirana / Grocery",
                DesiredSlug = "sharma-kirana",
                OwnerFirstName = "Sunil",
                OwnerLastName = "Sharma",
                ContactEmail = "sunil@sharmakirana.com",
                ContactPhone = "9876501234",
                Status = StoreRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.StoreRequests.AddAsync(storeRequest);
            await dbContext.SaveChangesAsync();

            var handler = new ApproveStoreRequestCommandHandler(dbContext);
            var command = new ApproveStoreRequestCommand(
                301,
                new ReviewStoreRequestDto
                {
                    AdminNotes = "Approved with FreshMart Kirana layout.",
                    AssignedIndustryType = IndustryType.KiranaGrocery,
                    Subdomain = "sharma.dukaanonline.com"
                },
                ReviewerId: 1,
                RemoteIpAddress: "127.0.0.1"
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();

            var createdTenant = await dbContext.Tenants
                .Include(t => t.Settings)
                .FirstOrDefaultAsync(t => t.Slug == "sharma-kirana");

            createdTenant.Should().NotBeNull();
            createdTenant!.IndustryType.Should().Be(IndustryType.KiranaGrocery);
            createdTenant.PrimaryDomain.Should().Be("sharma.dukaanonline.com");
            createdTenant.Settings.Should().NotBeNull();
            createdTenant.Settings!.PrimaryColor.Should().Be("#15803d"); // FreshMart Forest Green
            createdTenant.Settings.TaxPercentage.Should().Be(0m); // Grocery fresh essentials

            // Verify starter categories seeded for this tenant
            var seededCategories = await dbContext.Category
                .Where(c => c.TenantId == createdTenant.TenantId)
                .ToListAsync();

            seededCategories.Should().NotBeEmpty();
            seededCategories.Select(c => c.Name).Should().Contain("Fresh Vegetables & Fruits");
            seededCategories.Select(c => c.Name).Should().Contain("Dairy & Milk");
        }

        [Fact]
        public async Task UpdateDemoBooking_Completes_Demo_And_Updates_StoreRequest_Status()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();

            var storeRequest = new StoreRequest
            {
                StoreRequestId = 401,
                ReferenceNumber = "APP-20261104-FOOD",
                BusinessName = "Biryani Central",
                StoreName = "Biryani Central",
                BusinessCategory = "Food / Restaurant",
                DesiredSlug = "biryani-central",
                OwnerFirstName = "Farhan",
                OwnerLastName = "Khan",
                ContactEmail = "farhan@biryani.com",
                ContactPhone = "9800112233",
                Status = StoreRequestStatus.DemoScheduled,
                CreatedAt = DateTime.UtcNow
            };

            var demoBooking = new DemoBooking
            {
                BookingId = 77,
                StoreRequestId = 401,
                ScheduledDate = DateTime.UtcNow.Date,
                ScheduledStartTime = new TimeSpan(14, 0, 0),
                ScheduledEndTime = new TimeSpan(14, 45, 0),
                Status = DemoBookingStatus.Scheduled,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.StoreRequests.AddAsync(storeRequest);
            await dbContext.DemoBookings.AddAsync(demoBooking);
            await dbContext.SaveChangesAsync();

            var handler = new UpdateDemoBookingCommandHandler(dbContext);
            var command = new UpdateDemoBookingCommand(
                77,
                new UpdateDemoBookingDto
                {
                    Status = DemoBookingStatus.Completed,
                    Notes = "Discussed menu add-ons and online table ordering. Merchant selected FOODLY template.",
                    RecommendedTemplate = "FOODLY"
                },
                ConsultantUserId: 1
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content!.Status.Should().Be(DemoBookingStatus.Completed.ToString());
            result.Content.RecommendedTemplate.Should().Be("FOODLY");

            var updatedBooking = await dbContext.DemoBookings.FindAsync(77);
            updatedBooking!.Status.Should().Be(DemoBookingStatus.Completed);
            updatedBooking.OutcomeNotes.Should().Contain("FOODLY template");

            var updatedRequest = await dbContext.StoreRequests.FindAsync(401);
            updatedRequest!.Status.Should().Be(StoreRequestStatus.DemoCompleted);
        }

        [Fact]
        public async Task TenantResolutionMiddleware_SuperAdminLogin_WithDukaanOnlineHeader_BypassesNotFound_AndSetsSuperAdminMode()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var tenantContext = new TenantContext();

            var context = new DefaultHttpContext();
            context.Request.Path = "/api/admin/auth/super-admin-login";
            context.Request.Headers["X-Tenant-Slug"] = "dukaanonline";
            context.Response.Body = new MemoryStream();

            bool nextCalled = false;
            var middleware = new TenantResolutionMiddleware(next: (innerCtx) =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            }, memoryCache);

            // Act
            await middleware.InvokeAsync(context, tenantContext, dbContext);

            // Assert
            nextCalled.Should().BeTrue("Pipeline should continue to AdminAuthController without halting at 404");
            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            tenantContext.IsSuperAdminRequest.Should().BeTrue("Platform administrative routes must activate Super Admin mode");
        }

        [Fact]
        public async Task TenantResolutionMiddleware_NonExistentStore_Returns404NotFound_StoreNotFound()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var tenantContext = new TenantContext();

            var context = new DefaultHttpContext();
            context.Request.Path = "/api/store/non-existent-store/products";
            context.Response.Body = new MemoryStream();

            bool nextCalled = false;
            var middleware = new TenantResolutionMiddleware(next: (innerCtx) =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            }, memoryCache);

            // Act
            await middleware.InvokeAsync(context, tenantContext, dbContext);

            // Assert
            nextCalled.Should().BeFalse("Pipeline must halt for non-existent explicit stores");
            context.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        }

        [Fact]
        public async Task TenantResolutionMiddleware_OnHoldStore_Returns503ServiceUnavailable_StoreOnHold()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var tenantContext = new TenantContext();

            var suspendedStore = new Tenant
            {
                TenantId = 60,
                Slug = "suspended-store",
                StoreName = "Suspended Kirana",
                Status = TenantStatus.OnHold,
                SuspensionReason = "Payment Overdue"
            };
            await dbContext.Tenants.AddAsync(suspendedStore);
            await dbContext.SaveChangesAsync();

            var context = new DefaultHttpContext();
            context.Request.Path = "/api/store/suspended-store/products";
            context.Response.Body = new MemoryStream();

            bool nextCalled = false;
            var middleware = new TenantResolutionMiddleware(next: (innerCtx) =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            }, memoryCache);

            // Act
            await middleware.InvokeAsync(context, tenantContext, dbContext);

            // Assert
            nextCalled.Should().BeFalse("Pipeline must stop and return 503 for suspended stores");
            context.Response.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
        }

        [Fact]
        public async Task TenantResolutionMiddleware_OnHoldStore_Bypassed_ForSuperAdministrator()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var tenantContext = new TenantContext();

            var suspendedStore = new Tenant
            {
                TenantId = 61,
                Slug = "patel-provisions-test",
                StoreName = "Patel Provisions Test",
                Status = TenantStatus.OnHold,
                SuspensionReason = "Subscription expired"
            };
            await dbContext.Tenants.AddAsync(suspendedStore);
            await dbContext.SaveChangesAsync();

            var context = new DefaultHttpContext();
            context.Request.Path = "/api/store/patel-provisions-test/products";
            context.Response.Body = new MemoryStream();

            // Set SuperAdministrator user identity
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "SuperAdministrator")
            }, "TestAuth");
            context.User = new ClaimsPrincipal(identity);

            bool nextCalled = false;
            var middleware = new TenantResolutionMiddleware(next: (innerCtx) =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            }, memoryCache);

            // Act
            await middleware.InvokeAsync(context, tenantContext, dbContext);

            // Assert
            nextCalled.Should().BeTrue("SuperAdministrator should be able to view and manage suspended stores");
            context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            tenantContext.IsSuperAdminRequest.Should().BeTrue();
        }
        [Fact]
        public void TestTokenValidation()
        {
            var jwtSettings = new Application.Common.Models.JwtSettings();
            var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwtSettings.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(ClaimTypes.Role, "SuperAdministrator"),
                new Claim("role", "SuperAdministrator")
            };
            var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
                issuer: jwtSettings.Issuer,
                audience: null,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: creds);
            var tokenString = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);

            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = false,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                RoleClaimType = ClaimTypes.Role
            };

            var principal = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ValidateToken(tokenString, parameters, out var securityToken);
            principal.IsInRole("SuperAdministrator").Should().BeTrue();
        }

        [Fact]
        public async Task SetTenantHoldStatus_WithoutReason_FailsWithDescriptiveError()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var tenant = new Tenant
            {
                TenantId = 70,
                Slug = "quick-kirana",
                StoreName = "Quick Kirana",
                IndustryType = IndustryType.KiranaGrocery,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };
            await dbContext.Tenants.AddAsync(tenant);
            await dbContext.SaveChangesAsync();

            var handler = new SetTenantHoldStatusCommandHandler(dbContext);
            var command = new SetTenantHoldStatusCommand(
                70,
                new TenantHoldRequestDto
                {
                    PutOnHold = true,
                    Reason = "   " // Empty reason
                },
                AdminUserId: 1
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeFalse();
            result.Message.Should().Contain("mandatory suspension/hold reason");

            // Verify tenant is still Active
            var unchanged = await dbContext.Tenants.FindAsync(70);
            unchanged!.Status.Should().Be(TenantStatus.Active);
        }

        [Fact]
        public async Task SetTenantHoldStatus_WithMemoryCache_EvictsTenantCacheKeys()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var memoryCache = new MemoryCache(new MemoryCacheOptions());

            var tenant = new Tenant
            {
                TenantId = 75,
                Slug = "patel-provisions",
                StoreName = "Patel Provisions",
                CustomDomain = "www.patelprovisions.com",
                IndustryType = IndustryType.KiranaGrocery,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };
            await dbContext.Tenants.AddAsync(tenant);
            await dbContext.SaveChangesAsync();

            // Populate cache as if requests had hit the store earlier
            memoryCache.Set("tenant:id:75", tenant);
            memoryCache.Set("tenant:slug:patel-provisions", tenant);
            memoryCache.Set("tenant:host:www.patelprovisions.com", tenant);
            memoryCache.Set("tenant:default", tenant);

            var handler = new SetTenantHoldStatusCommandHandler(dbContext, memoryCache);
            var command = new SetTenantHoldStatusCommand(
                75,
                new TenantHoldRequestDto
                {
                    PutOnHold = true,
                    Reason = "Annual License Verification Required",
                    Notes = "Notified seller via email on 01-Nov."
                },
                AdminUserId: 1
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content!.Status.Should().Be(TenantStatus.OnHold);

            // Verify cache keys are evicted immediately
            memoryCache.TryGetValue("tenant:id:75", out _).Should().BeFalse("ID cache key must be purged");
            memoryCache.TryGetValue("tenant:slug:patel-provisions", out _).Should().BeFalse("Slug cache key must be purged");
            memoryCache.TryGetValue("tenant:host:www.patelprovisions.com", out _).Should().BeFalse("Host cache key must be purged");
            memoryCache.TryGetValue("tenant:default", out _).Should().BeFalse("Default cache key must be purged");
        }

        [Fact]
        public async Task ApproveStoreRequest_Assigns_FoodRestaurant_Industry_And_Seeds_FoodCategories()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();

            var storeRequest = new StoreRequest
            {
                StoreRequestId = 501,
                ReferenceNumber = "APP-20261105-REST1",
                BusinessName = "Tandoor Express Cloud Kitchen",
                StoreName = "Tandoor Express",
                BusinessCategory = "Food / Restaurant",
                DesiredSlug = "tandoor-express",
                OwnerFirstName = "Vikas",
                OwnerLastName = "Khanna",
                ContactEmail = "vikas@tandoorexpress.in",
                ContactPhone = "9820011223",
                Status = StoreRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.StoreRequests.AddAsync(storeRequest);
            await dbContext.SaveChangesAsync();

            var handler = new ApproveStoreRequestCommandHandler(dbContext);
            var command = new ApproveStoreRequestCommand(
                501,
                new ReviewStoreRequestDto
                {
                    AdminNotes = "Approved with FOODLY restaurant layout.",
                    AssignedIndustryType = IndustryType.FoodRestaurant,
                    Subdomain = "tandoor.dukaanonline.com"
                },
                ReviewerId: 1,
                RemoteIpAddress: "127.0.0.1"
            );

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();

            var createdTenant = await dbContext.Tenants
                .Include(t => t.Settings)
                .FirstOrDefaultAsync(t => t.Slug == "tandoor-express");

            createdTenant.Should().NotBeNull();
            createdTenant!.IndustryType.Should().Be(IndustryType.FoodRestaurant);
            createdTenant.PrimaryDomain.Should().Be("tandoor.dukaanonline.com");
            createdTenant.Settings.Should().NotBeNull();
            createdTenant.Settings!.PrimaryColor.Should().Be("#ea580c"); // FOODLY Orange
            createdTenant.Settings.TaxPercentage.Should().Be(5.0m); // Restaurant 5% GST

            // Verify food starter categories seeded for this tenant
            var seededCategories = await dbContext.Category
                .Where(c => c.TenantId == createdTenant.TenantId)
                .ToListAsync();

            seededCategories.Should().NotBeEmpty();
            seededCategories.Select(c => c.Name).Should().Contain("Appetizers & Starters");
            seededCategories.Select(c => c.Name).Should().Contain("Main Course Specialties");
            seededCategories.Select(c => c.Name).Should().Contain("Combos & Thalis");
        }
    }
}
