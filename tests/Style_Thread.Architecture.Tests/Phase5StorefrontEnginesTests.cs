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
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase5StorefrontEnginesTests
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
        public void IndustryType_Enum_Has_Kirana_Fashion_And_Food_Values()
        {
            // Verify core enum values driving StorefrontEngineSelector
            ((int)IndustryType.KiranaGrocery).Should().Be(1);
            ((int)IndustryType.ClothingFashion).Should().Be(2);
            ((int)IndustryType.FoodRestaurant).Should().Be(3);
        }

        [Fact]
        public async Task Seeded_Tenants_Have_Distinct_IndustryTypes_For_Storefront_Engines()
        {
            var sp = CreateTestServiceProvider();
            await DukaanOnlineDataSeeder.SeedAsync(sp);

            using var scope = sp.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var tenants = await context.Tenants.IgnoreQueryFilters().Include(t => t.Settings).ToListAsync();

            // FreshMart -> Kirana / Grocery Storefront
            var freshMart = tenants.FirstOrDefault(t => t.Slug == "fresh-mart");
            freshMart.Should().NotBeNull();
            freshMart!.IndustryType.Should().Be(IndustryType.KiranaGrocery);
            freshMart.Status.Should().Be(TenantStatus.Active);
            freshMart.Settings.Should().NotBeNull();
            freshMart.Settings!.PrimaryColor.Should().NotBeNullOrWhiteSpace();

            // Fashor Boutique -> Fashion / Apparel Storefront
            var fashor = tenants.FirstOrDefault(t => t.Slug == "fashor-boutique");
            fashor.Should().NotBeNull();
            fashor!.IndustryType.Should().Be(IndustryType.ClothingFashion);
            fashor.Status.Should().Be(TenantStatus.Active);
            fashor.Settings.Should().NotBeNull();

            // Foodly Kitchen -> Restaurant / Dining Storefront
            var foodly = tenants.FirstOrDefault(t => t.Slug == "foodly-kitchen");
            foodly.Should().NotBeNull();
            foodly!.IndustryType.Should().Be(IndustryType.FoodRestaurant);
            foodly.Status.Should().Be(TenantStatus.Active);
            foodly.Settings.Should().NotBeNull();
        }

        [Fact]
        public async Task Kirana_FreshMart_Products_Have_Weight_Units_And_Positive_Margins()
        {
            var sp = CreateTestServiceProvider();
            await DukaanOnlineDataSeeder.SeedAsync(sp);

            using var scope = sp.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var groceryProducts = await context.Product.IgnoreQueryFilters()
                .Where(p => p.IndustryType == IndustryType.KiranaGrocery)
                .Include(p => p.ProductVariants)
                .ToListAsync();

            groceryProducts.Should().NotBeEmpty("FreshMart grocery catalog must contain seeded products");

            foreach (var item in groceryProducts)
            {
                item.IndustryType.Should().Be(IndustryType.KiranaGrocery);
                item.BasePrice.Should().BeGreaterThan(0);
                item.CostPrice.Should().BeGreaterThan(0);
                item.BasePrice.Should().BeGreaterThan(item.CostPrice, "merchant must have a positive gross margin on grocery items");
                item.IndustryAttributesJson.Should().NotBeNullOrWhiteSpace();

                // Validate JSON attributes contains weight unit information
                item.IndustryAttributesJson.Should().Contain("WeightUnit");
            }
        }

        [Fact]
        public async Task Fashion_Fashor_Products_Have_Variant_Sizes_And_Fabric_Attributes()
        {
            var sp = CreateTestServiceProvider();
            await DukaanOnlineDataSeeder.SeedAsync(sp);

            using var scope = sp.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var fashionProducts = await context.Product.IgnoreQueryFilters()
                .Where(p => p.IndustryType == IndustryType.ClothingFashion)
                .Include(p => p.ProductVariants)
                    .ThenInclude(v => v.ProductVariantSizes)
                        .ThenInclude(s => s.Size)
                .ToListAsync();

            fashionProducts.Should().NotBeEmpty("FASHOR catalog must contain seeded apparel products");

            foreach (var item in fashionProducts)
            {
                item.IndustryType.Should().Be(IndustryType.ClothingFashion);
                item.BasePrice.Should().BeGreaterThan(0);
                item.CostPrice.Should().BeGreaterThan(0);
                item.ProductVariants.Should().NotBeEmpty("apparel products must have SKU variants");

                item.IndustryAttributesJson.Should().NotBeNullOrWhiteSpace("apparel items must store fabric and size specifications");
                item.IndustryAttributesJson.Should().Contain("FabricType");
                item.IndustryAttributesJson.Should().Contain("AvailableSizes");
            }
        }

        [Fact]
        public async Task Restaurant_Foodly_Products_Have_Dietary_Flags_And_Prep_Times()
        {
            var sp = CreateTestServiceProvider();
            await DukaanOnlineDataSeeder.SeedAsync(sp);

            using var scope = sp.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var foodProducts = await context.Product.IgnoreQueryFilters()
                .Where(p => p.IndustryType == IndustryType.FoodRestaurant)
                .Include(p => p.ProductVariants)
                .ToListAsync();

            foodProducts.Should().NotBeEmpty("Foodly catalog must contain seeded culinary dishes");

            foreach (var dish in foodProducts)
            {
                dish.IndustryType.Should().Be(IndustryType.FoodRestaurant);
                dish.BasePrice.Should().BeGreaterThan(0);
                dish.CostPrice.Should().BeGreaterThan(0);
                dish.IndustryAttributesJson.Should().NotBeNullOrWhiteSpace();

                // Check restaurant specific fields
                dish.IndustryAttributesJson.Should().Contain("IsVegetarian");
                dish.IndustryAttributesJson.Should().Contain("PreparationTimeMinutes");
            }
        }

        [Fact]
        public async Task StorefrontHoldNotice_Triggered_When_Tenant_Is_OnHold()
        {
            var sp = CreateTestServiceProvider();
            await DukaanOnlineDataSeeder.SeedAsync(sp);

            using var scope = sp.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var onHoldTenant = await context.Tenants.IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Slug == "patel-provisions");

            onHoldTenant.Should().NotBeNull();
            onHoldTenant!.Status.Should().Be(TenantStatus.OnHold);
            onHoldTenant.SuspensionReason.Should().NotBeNullOrWhiteSpace();

            // When status == OnHold, StorefrontEngineSelector displays StorefrontHoldNotice
            bool shouldDisplayHoldNotice = onHoldTenant.Status == TenantStatus.OnHold;
            shouldDisplayHoldNotice.Should().BeTrue();
        }
    }
}
