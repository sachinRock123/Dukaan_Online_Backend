using Application.Common.Interfaces;
using Application.Interfaces;
using Domain.Entities;
using FluentAssertions;
using InfraStructure.Context;
using InfraStructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase6DataSeederVerificationTests
    {
        private class TestTenantContext : ITenantContext
        {
            public int? CurrentTenantId { get; set; } = 1;
            public string? CurrentTenantSlug { get; set; } = "default";
            public Tenant? CurrentTenant { get; set; }
            public bool IsSuperAdminRequest { get; set; } = true;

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

        private IServiceProvider CreateTestServiceProvider()
        {
            var services = new ServiceCollection();
            var dbName = Guid.NewGuid().ToString();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(dbName));

            services.AddScoped<IApplicationDbcontext>(sp => sp.GetRequiredService<ApplicationDbContext>());
            services.AddScoped<ITenantContext, TestTenantContext>();

            services.AddIdentity<Customer, Role>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 6;
                options.SignIn.RequireConfirmedAccount = true;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            services.AddLogging(builder => builder.AddDebug());

            return services.BuildServiceProvider();
        }

        [Fact]
        public async Task DukaanOnlineDataSeeder_Populates_All_Roles_Tenants_Users_And_Industry_Catalogs()
        {
            // Arrange
            var sp = CreateTestServiceProvider();

            // Act
            await DukaanOnlineDataSeeder.SeedAsync(sp);

            // Assert
            using var scope = sp.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Customer>>();

            // 1. Verify Users & Roles
            var superAdmin = await userManager.FindByEmailAsync("superadmin@dukaanonline.com");
            superAdmin.Should().NotBeNull();
            (await userManager.IsInRoleAsync(superAdmin!, "SuperAdministrator")).Should().BeTrue();
            superAdmin!.EmailConfirmed.Should().BeTrue();

            var kiranaSeller = await userManager.FindByEmailAsync("kirana.seller@dukaanonline.com");
            kiranaSeller.Should().NotBeNull();
            (await userManager.IsInRoleAsync(kiranaSeller!, "StoreAdmin")).Should().BeTrue();

            var fashionSeller = await userManager.FindByEmailAsync("fashion.seller@dukaanonline.com");
            fashionSeller.Should().NotBeNull();
            (await userManager.IsInRoleAsync(fashionSeller!, "Seller")).Should().BeTrue();

            var foodlySeller = await userManager.FindByEmailAsync("foodly.seller@dukaanonline.com");
            foodlySeller.Should().NotBeNull();
            (await userManager.IsInRoleAsync(foodlySeller!, "StoreAdmin")).Should().BeTrue();

            var patelSeller = await userManager.FindByEmailAsync("patel.seller@dukaanonline.com");
            patelSeller.Should().NotBeNull();

            var customer = await userManager.FindByEmailAsync("customer@dukaanonline.com");
            customer.Should().NotBeNull();

            // 2. Verify Tenants
            var tenants = await context.Tenants.IgnoreQueryFilters().Include(t => t.Settings).ToListAsync();
            tenants.Should().Contain(t => t.Slug == "fresh-mart" && t.IndustryType == IndustryType.KiranaGrocery && t.Status == TenantStatus.Active);
            tenants.Should().Contain(t => t.Slug == "fashor-boutique" && t.IndustryType == IndustryType.ClothingFashion && t.Status == TenantStatus.Active);
            tenants.Should().Contain(t => t.Slug == "foodly-kitchen" && t.IndustryType == IndustryType.FoodRestaurant && t.Status == TenantStatus.Active);
            tenants.Should().Contain(t => t.Slug == "patel-provisions" && t.Status == TenantStatus.OnHold);

            var patelTenant = tenants.First(t => t.Slug == "patel-provisions");
            patelTenant.SuspensionReason.Should().NotBeNullOrWhiteSpace();

            // 3. Verify Products & Industry-specific Attributes
            var products = await context.Product.IgnoreQueryFilters().Include(p => p.ProductVariants).ToListAsync();

            // Kirana product check
            var tomato = products.FirstOrDefault(p => p.SKU == "VEG-TOM-01");
            tomato.Should().NotBeNull();
            tomato!.IndustryType.Should().Be(IndustryType.KiranaGrocery);
            tomato.IndustryAttributesJson.Should().Contain("WeightUnit");
            tomato.BasePrice.Should().Be(38m);
            tomato.CostPrice.Should().Be(22m);

            // Fashion product check
            var shirt = products.FirstOrDefault(p => p.SKU == "FSH-SH-NVY");
            shirt.Should().NotBeNull();
            shirt!.IndustryType.Should().Be(IndustryType.ClothingFashion);
            shirt.IndustryAttributesJson.Should().Contain("FabricType");

            // Food product check
            var paneer = products.FirstOrDefault(p => p.SKU == "FDL-PAN-01");
            paneer.Should().NotBeNull();
            paneer!.IndustryType.Should().Be(IndustryType.FoodRestaurant);
            paneer.IndustryAttributesJson.Should().Contain("IsVegetarian");
            paneer.IndustryAttributesJson.Should().Contain("PreparationTimeMinutes");

            // 4. Verify Memberships
            var memberships = await context.TenantUserMemberships.IgnoreQueryFilters().ToListAsync();
            memberships.Should().NotBeEmpty();
            memberships.Should().Contain(m => m.UserId == kiranaSeller!.Id && m.Role == "StoreAdmin");

            // 5. Verify Orders with COGS
            var orders = await context.Order.IgnoreQueryFilters().Include(o => o.OrderItems).ToListAsync();
            orders.Should().NotBeEmpty();
            orders.Should().OnlyContain(o => o.TotalCostOfGoods > 0, "all seeded orders must record valid COGS for seller profit margin calculations");

            // 6. Verify Demo Bookings
            var demos = await context.DemoBookings.ToListAsync();
            demos.Should().HaveCountGreaterOrEqualTo(3);

            // 7. Verify Store Requests (Applications)
            var apps = await context.StoreRequests.ToListAsync();
            apps.Should().Contain(a => a.ReferenceNumber == "APP-2026-901" && a.Status == StoreRequestStatus.Pending);
            apps.Should().Contain(a => a.ReferenceNumber == "APP-2026-903" && a.Status == StoreRequestStatus.Approved);

            // 8. Verify Platform Invoices (including overdue invoice for Patel Provisions)
            var invoices = await context.PlatformInvoices.IgnoreQueryFilters().ToListAsync();
            invoices.Should().Contain(i => i.InvoiceNumber == "INV-2026-PATEL-10" && i.Status == PlatformInvoiceStatus.Overdue);
        }
    }
}
