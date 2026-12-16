using Application.Interfaces;
using Domain.Entities;
using InfraStructure.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace InfraStructure.Persistence
{
    public static class DukaanOnlineDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Customer>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
            var logger = scope.ServiceProvider.GetService<ILogger<ApplicationDbContext>>();

            logger?.LogInformation("Starting DukaanOnline comprehensive data seeding...");

            // 1. Ensure Database & Tables Exist
            await context.Database.EnsureCreatedAsync();
            await EnsureSQLiteSchemaUpToDateAsync(context);

            // 2. Seed Identity Roles
            string[] requiredRoles =
            {
                "SuperAdministrator",
                "Administrator",
                "StoreAdmin",
                "Seller",
                "StoreSeller",
                "StoreCustomer",
                "Visitor"
            };

            foreach (var roleName in requiredRoles)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new Role
                    {
                        Name = roleName,
                        NormalizedName = roleName.ToUpperInvariant(),
                        Description = $"Platform role {roleName}",
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // 3. Seed Users
            var superAdmin = await EnsureUserAsync(userManager, roleManager,
                email: "superadmin@dukaanonline.com",
                password: "SuperAdmin@123",
                firstName: "Platform",
                lastName: "Super Admin",
                address: "DukaanOnline HQ, Tech Park, Cyber City, Gurugram, India",
                roles: new[] { "SuperAdministrator", "Administrator" });

            // Also seed alias platform super admin for quick convenience
            await EnsureUserAsync(userManager, roleManager,
                email: "superadmin@platform.com",
                password: "Admin@123",
                firstName: "Platform",
                lastName: "Root Admin",
                address: "DukaanOnline Platform Operations",
                roles: new[] { "SuperAdministrator", "Administrator" });

            var kiranaSeller = await EnsureUserAsync(userManager, roleManager,
                email: "kirana.seller@dukaanonline.com",
                password: "Seller@123",
                firstName: "Ramesh",
                lastName: "Gupta",
                address: "Shop #14, Sector 15 Market, Noida, Uttar Pradesh",
                roles: new[] { "Administrator", "StoreAdmin", "Seller" });

            var fashionSeller = await EnsureUserAsync(userManager, roleManager,
                email: "fashion.seller@dukaanonline.com",
                password: "Seller@123",
                firstName: "Ananya",
                lastName: "Kapoor",
                address: "Plot 88, Indiranagar 100ft Road, Bengaluru, Karnataka",
                roles: new[] { "Administrator", "StoreAdmin", "Seller" });

            var fashorSeller = await EnsureUserAsync(userManager, roleManager,
                email: "seller@fashor.com",
                password: "Seller@123",
                firstName: "Ananya",
                lastName: "Kapoor",
                address: "Fashor Boutique Flagship, Bengaluru, Karnataka",
                roles: new[] { "Administrator", "StoreAdmin", "Seller" });

            var urbanThreadsAdmin = await EnsureUserAsync(userManager, roleManager,
                email: "admin@urbanthreads.com",
                password: "Admin@123",
                firstName: "Urban",
                lastName: "Admin",
                address: "Urban Threads Flagship Store, Bengaluru",
                roles: new[] { "Administrator", "StoreAdmin", "Seller" });

            var foodlySeller = await EnsureUserAsync(userManager, roleManager,
                email: "foodly.seller@dukaanonline.com",
                password: "Seller@123",
                firstName: "Vikram",
                lastName: "Malhotra",
                address: "Kitchen Unit 4, Lower Parel West, Mumbai, Maharashtra",
                roles: new[] { "Administrator", "StoreAdmin", "Seller" });

            var patelSeller = await EnsureUserAsync(userManager, roleManager,
                email: "patel.seller@dukaanonline.com",
                password: "Seller@123",
                firstName: "Kirit",
                lastName: "Patel",
                address: "Station Road, Anand, Gujarat",
                roles: new[] { "StoreAdmin", "Seller" });

            var styleThreadSeller = await EnsureUserAsync(userManager, roleManager,
                email: "stylethread.seller@dukaanonline.com",
                password: "Seller@123",
                firstName: "Siddharth",
                lastName: "Mehta",
                address: "StyleThread Flagship Atelier, 100ft Road, Indiranagar, Bengaluru - 560038",
                roles: new[] { "Administrator", "StoreAdmin", "Seller" });

            var styleThreadSeller2 = await EnsureUserAsync(userManager, roleManager,
                email: "seller@stylethread.com",
                password: "Seller@123",
                firstName: "Siddharth",
                lastName: "Mehta",
                address: "StyleThread Flagship Atelier, 100ft Road, Indiranagar, Bengaluru - 560038",
                roles: new[] { "Administrator", "StoreAdmin", "Seller" });

            var customer1 = await EnsureUserAsync(userManager, roleManager,
                email: "customer@dukaanonline.com",
                password: "Customer@123",
                firstName: "Aarav",
                lastName: "Verma",
                address: "Flat 402, Sunrise Residency, Whitefield, Bengaluru - 560066",
                roles: new[] { "Visitor", "StoreCustomer" });

            var fashorCustomer = await EnsureUserAsync(userManager, roleManager,
                email: "customer@fashor.com",
                password: "Customer@123",
                firstName: "Aanya",
                lastName: "Sharma",
                address: "Apt 12B, The Oberoi Residences, 100ft Road, Bengaluru",
                roles: new[] { "Visitor", "StoreCustomer" });

            var styleThreadCustomer = await EnsureUserAsync(userManager, roleManager,
                email: "customer@stylethread.com",
                password: "Customer@123",
                firstName: "Kabir",
                lastName: "Malhotra",
                address: "Penthouse 6A, Indiranagar, Bengaluru",
                roles: new[] { "Visitor", "StoreCustomer" });

            var customer2 = await EnsureUserAsync(userManager, roleManager,
                email: "rahul.sharma@example.com",
                password: "Customer@123",
                firstName: "Rahul",
                lastName: "Sharma",
                address: "House 12, Block C, Malviya Nagar, New Delhi - 110017",
                roles: new[] { "Visitor", "StoreCustomer" });

            // 4. Seed Tenants
            var tenantFreshMart = await EnsureTenantAsync(context,
                slug: "fresh-mart",
                storeName: "FreshMart Daily Kirana",
                industry: IndustryType.KiranaGrocery,
                status: TenantStatus.Active,
                ownerId: kiranaSeller.Id,
                primaryDomain: "freshmart.dukaanonline.com",
                settings: new TenantSettings
                {
                    PrimaryColor = "#059669",
                    AccentColor = "#10b981",
                    BackgroundColor = "#f0fdf4",
                    HeroTitle = "Fresh Groceries Delivered in 15 Minutes",
                    HeroSubtitle = "Farm fresh vegetables, daily dairy, pulses, and kitchen essentials at local wholesale prices.",
                    BannerImageUrl = "https://images.unsplash.com/photo-1542838132-92c53300491e?auto=format&fit=crop&w=1200&q=80",
                    Currency = "INR",
                    FreeShippingThreshold = 299m,
                    DefaultShippingFee = 30m,
                    TaxPercentage = 5m,
                    SupportEmail = "care@freshmart.in",
                    SupportPhone = "+91 98765 43210"
                });

            var tenantFashor = await EnsureTenantAsync(context,
                slug: "fashor-boutique",
                storeName: "Fashor Boutique & Trends",
                industry: IndustryType.ClothingFashion,
                status: TenantStatus.Active,
                ownerId: fashionSeller.Id,
                primaryDomain: "fashor.dukaanonline.com",
                settings: new TenantSettings
                {
                    PrimaryColor = "#4f46e5",
                    AccentColor = "#ec4899",
                    BackgroundColor = "#faf5ff",
                    HeroTitle = "Runway Fashion & Contemporary Ethnic Wear",
                    HeroSubtitle = "Handcrafted designer wear, breathable pure linens, and modern silhouettes made for comfort.",
                    BannerImageUrl = "https://images.unsplash.com/photo-1490481651871-ab68de25d43d?auto=format&fit=crop&w=1200&q=80",
                    Currency = "INR",
                    FreeShippingThreshold = 999m,
                    DefaultShippingFee = 75m,
                    TaxPercentage = 12m,
                    SupportEmail = "style@fashorboutique.com",
                    SupportPhone = "+91 91234 56789"
                });

            var tenantFoodly = await EnsureTenantAsync(context,
                slug: "foodly-kitchen",
                storeName: "Foodly Cloud Kitchen & Bistro",
                industry: IndustryType.FoodRestaurant,
                status: TenantStatus.Active,
                ownerId: foodlySeller.Id,
                primaryDomain: "foodly.dukaanonline.com",
                settings: new TenantSettings
                {
                    PrimaryColor = "#ea580c",
                    AccentColor = "#e11d48",
                    BackgroundColor = "#fff7ed",
                    HeroTitle = "Delicious Gourmet Meals Cooked Fresh & Delivered Hot",
                    HeroSubtitle = "Authentic North Indian curries, aromatic dum biryanis, and chef specials prepared with authentic spices.",
                    BannerImageUrl = "https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=1200&q=80",
                    Currency = "INR",
                    FreeShippingThreshold = 499m,
                    DefaultShippingFee = 40m,
                    TaxPercentage = 5m,
                    SupportEmail = "orders@foodlykitchen.com",
                    SupportPhone = "+91 99887 76655"
                });

            var tenantPatel = await EnsureTenantAsync(context,
                slug: "patel-provisions",
                storeName: "Patel Provisions & General Store",
                industry: IndustryType.KiranaGrocery,
                status: TenantStatus.OnHold,
                ownerId: patelSeller.Id,
                primaryDomain: "patelprovisions.dukaanonline.com",
                suspensionReason: "Platform Subscription Invoice #INV-2026-PATEL-10 is overdue by 30 days. Storefront temporarily suspended pending settlement.",
                suspendedAt: DateTime.UtcNow.AddDays(-2),
                settings: new TenantSettings
                {
                    PrimaryColor = "#64748b",
                    AccentColor = "#475569",
                    BackgroundColor = "#f8fafc",
                    HeroTitle = "Patel Provisions Online Store",
                    HeroSubtitle = "Your reliable neighborhood provision supplier.",
                    Currency = "INR",
                    FreeShippingThreshold = 499m,
                    DefaultShippingFee = 35m,
                    TaxPercentage = 5m,
                    SupportEmail = "help@patelprovisions.com",
                    SupportPhone = "+91 98450 12345"
                });

            var tenantStyleThread = await EnsureTenantAsync(context,
                slug: "style-thread",
                storeName: "StyleThread",
                industry: IndustryType.ClothingFashion,
                status: TenantStatus.Active,
                ownerId: styleThreadSeller.Id,
                primaryDomain: "stylethread.dukaanonline.com",
                settings: new TenantSettings
                {
                    PrimaryColor = "#0f172a",
                    AccentColor = "#d97706",
                    BackgroundColor = "#ffffff",
                    HeroTitle = "Threads That Define Your Style",
                    HeroSubtitle = "Contemporary luxury menswear, tailored silhouettes, pure linens, selvedge denim & urban essentials.",
                    BannerImageUrl = "https://images.unsplash.com/photo-1490481651871-ab68de25d43d?auto=format&fit=crop&w=1920&q=85",
                    LogoUrl = "/assets/brands/stylethread/stylethread-logo.png",
                    FaviconUrl = "/assets/brands/stylethread/stylethread-icon.png",
                    Currency = "INR",
                    FreeShippingThreshold = 999m,
                    DefaultShippingFee = 75m,
                    TaxPercentage = 12m,
                    SupportEmail = "concierge@stylethread.com",
                    SupportPhone = "+91 98450 77123"
                });

            // 5. Ensure Memberships - Strictly Segregated Store Admins and Customers
            await EnsureMembershipAsync(context, tenantFreshMart.TenantId, kiranaSeller.Id, "StoreAdmin");
            await EnsureMembershipAsync(context, tenantFashor.TenantId, fashionSeller.Id, "StoreAdmin");
            await EnsureMembershipAsync(context, tenantFashor.TenantId, fashorSeller.Id, "StoreAdmin");
            await EnsureMembershipAsync(context, tenantFashor.TenantId, urbanThreadsAdmin.Id, "StoreAdmin");
            await EnsureMembershipAsync(context, tenantFoodly.TenantId, foodlySeller.Id, "StoreAdmin");
            await EnsureMembershipAsync(context, tenantPatel.TenantId, patelSeller.Id, "StoreAdmin");
            await EnsureMembershipAsync(context, tenantStyleThread.TenantId, styleThreadSeller.Id, "StoreAdmin");
            await EnsureMembershipAsync(context, tenantStyleThread.TenantId, styleThreadSeller2.Id, "StoreAdmin");

            await EnsureMembershipAsync(context, tenantFreshMart.TenantId, customer1.Id, "StoreCustomer");
            await EnsureMembershipAsync(context, tenantFashor.TenantId, fashorCustomer.Id, "StoreCustomer");
            await EnsureMembershipAsync(context, tenantFashor.TenantId, customer1.Id, "StoreCustomer");
            await EnsureMembershipAsync(context, tenantStyleThread.TenantId, styleThreadCustomer.Id, "StoreCustomer");
            await EnsureMembershipAsync(context, tenantStyleThread.TenantId, customer1.Id, "StoreCustomer");
            await EnsureMembershipAsync(context, tenantFoodly.TenantId, customer1.Id, "StoreCustomer");
            await EnsureMembershipAsync(context, tenantFreshMart.TenantId, customer2.Id, "StoreCustomer");

            // 6. Ensure Customer Addresses
            await EnsureCustomerAddressAsync(context, tenantFreshMart.TenantId, customer1.Id,
                fullName: "Aarav Verma", phone: "9876543210", pincode: "560066",
                locality: "Whitefield", address1: "Flat 402, Sunrise Residency, ITPL Main Road",
                city: "Bengaluru", state: "Karnataka");

            await EnsureCustomerAddressAsync(context, tenantFashor.TenantId, fashorCustomer.Id,
                fullName: "Aanya Sharma", phone: "9876543210", pincode: "560001",
                locality: "Central Business District", address1: "Apt 12B, The Oberoi Residences, 100ft Road",
                city: "Bengaluru", state: "Karnataka");

            await EnsureCustomerAddressAsync(context, tenantStyleThread.TenantId, styleThreadCustomer.Id,
                fullName: "Kabir Malhotra", phone: "9845077123", pincode: "560038",
                locality: "Indiranagar", address1: "Penthouse 6A, Prestige Exotica, 100ft Road",
                city: "Bengaluru", state: "Karnataka");

            await EnsureCustomerAddressAsync(context, tenantFoodly.TenantId, customer1.Id,
                fullName: "Aarav Verma", phone: "9876543210", pincode: "560066",
                locality: "Whitefield", address1: "Flat 402, Sunrise Residency, ITPL Main Road",
                city: "Bengaluru", state: "Karnataka");

            // 7. Seed Subscriptions & Invoices
            await EnsureSubscriptionAndInvoicesAsync(context, tenantFreshMart.TenantId, isOverdue: false);
            await EnsureSubscriptionAndInvoicesAsync(context, tenantFashor.TenantId, isOverdue: false);
            await EnsureSubscriptionAndInvoicesAsync(context, tenantStyleThread.TenantId, isOverdue: false);
            await EnsureSubscriptionAndInvoicesAsync(context, tenantFoodly.TenantId, isOverdue: false);
            await EnsureSubscriptionAndInvoicesAsync(context, tenantPatel.TenantId, isOverdue: true);

            // 8. Seed Catalog & Products
            await SeedKiranaCatalogAsync(context, tenantFreshMart.TenantId);
            await SeedFashionCatalogAsync(context, tenantFashor.TenantId);
            await SeedStyleThreadCatalogAsync(context, tenantStyleThread.TenantId);
            await SeedFashionHierarchyAndStoreCategoriesAsync(context, tenantFashor.TenantId, tenantStyleThread.TenantId);
            await SeedRestaurantCatalogAsync(context, tenantFoodly.TenantId);

            // 9. Seed Sample Orders for KPI and Profit Analytics (Scoped by Store and Customer)
            await SeedOrdersAsync(context, tenantFreshMart.TenantId, customer1.Id);
            await SeedOrdersAsync(context, tenantFashor.TenantId, fashorCustomer.Id);
            await SeedOrdersAsync(context, tenantStyleThread.TenantId, styleThreadCustomer.Id);
            await SeedOrdersAsync(context, tenantFoodly.TenantId, customer1.Id);

            // 10. Seed Store Applications
            var storeRequests = await SeedStoreRequestsAsync(context, superAdmin.Id);

            // 11. Seed Demo Bookings (references created StoreRequests)
            await SeedDemoBookingsAsync(context, superAdmin.Id, storeRequests);

            logger?.LogInformation("DukaanOnline comprehensive data seeding completed successfully.");
        }

        private static async Task<Customer> EnsureUserAsync(
            UserManager<Customer> userManager,
            RoleManager<Role> roleManager,
            string email,
            string password,
            string firstName,
            string lastName,
            string address,
            string[] roles)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new Customer
                {
                    UserName = email,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    Address = address,
                    EmailConfirmed = true
                };

                var res = await userManager.CreateAsync(user, password);
                if (!res.Succeeded)
                {
                    var errors = string.Join(", ", res.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to create user {email}: {errors}");
                }
            }

            foreach (var r in roles)
            {
                if (await roleManager.RoleExistsAsync(r) && !await userManager.IsInRoleAsync(user, r))
                {
                    await userManager.AddToRoleAsync(user, r);
                }
            }

            return user;
        }

        private static async Task<Tenant> EnsureTenantAsync(
            ApplicationDbContext context,
            string slug,
            string storeName,
            IndustryType industry,
            TenantStatus status,
            int ownerId,
            string primaryDomain,
            TenantSettings settings,
            string? suspensionReason = null,
            DateTime? suspendedAt = null)
        {
            var tenant = await context.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .FirstOrDefaultAsync(t => t.Slug == slug);

            if (tenant == null)
            {
                tenant = new Tenant
                {
                    Slug = slug,
                    StoreName = storeName,
                    IndustryType = industry,
                    Status = status,
                    OwnerCustomerId = ownerId,
                    PrimaryDomain = primaryDomain,
                    SuspensionReason = suspensionReason,
                    SuspendedAt = suspendedAt,
                    CreatedAt = DateTime.UtcNow.AddMonths(-1),
                    Settings = settings
                };

                context.Tenants.Add(tenant);
                await context.SaveChangesAsync();
            }
            else
            {
                tenant.StoreName = storeName;
                tenant.Status = status;
                tenant.OwnerCustomerId = ownerId;
                tenant.SuspensionReason = suspensionReason;
                tenant.SuspendedAt = suspendedAt;
                if (tenant.Settings == null)
                {
                    settings.TenantId = tenant.TenantId;
                    tenant.Settings = settings;
                }
                else
                {
                    if (!string.IsNullOrEmpty(settings.LogoUrl)) tenant.Settings.LogoUrl = settings.LogoUrl;
                    if (!string.IsNullOrEmpty(settings.FaviconUrl)) tenant.Settings.FaviconUrl = settings.FaviconUrl;
                    if (!string.IsNullOrEmpty(settings.HeroTitle)) tenant.Settings.HeroTitle = settings.HeroTitle;
                    if (!string.IsNullOrEmpty(settings.HeroSubtitle)) tenant.Settings.HeroSubtitle = settings.HeroSubtitle;
                    if (!string.IsNullOrEmpty(settings.PrimaryColor)) tenant.Settings.PrimaryColor = settings.PrimaryColor;
                    if (!string.IsNullOrEmpty(settings.AccentColor)) tenant.Settings.AccentColor = settings.AccentColor;
                    if (!string.IsNullOrEmpty(settings.BannerImageUrl)) tenant.Settings.BannerImageUrl = settings.BannerImageUrl;
                }
                await context.SaveChangesAsync();
            }

            return tenant;
        }

        private static async Task EnsureMembershipAsync(ApplicationDbContext context, int tenantId, int userId, string role)
        {
            var existing = await context.TenantUserMemberships
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == userId && m.Role == role);

            if (existing == null)
            {
                context.TenantUserMemberships.Add(new TenantUserMembership
                {
                    TenantId = tenantId,
                    UserId = userId,
                    Role = role,
                    Status = MembershipStatus.Active,
                    AssignedAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync();
            }
        }

        private static async Task EnsureCustomerAddressAsync(
            ApplicationDbContext context,
            int tenantId,
            int customerId,
            string fullName,
            string phone,
            string pincode,
            string locality,
            string address1,
            string city,
            string state)
        {
            var existing = await context.CustomerAddresses
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.CustomerId == customerId);

            if (existing == null)
            {
                context.CustomerAddresses.Add(new CustomerAddress
                {
                    TenantId = tenantId,
                    CustomerId = customerId,
                    FullName = fullName,
                    Phone = phone,
                    Pincode = pincode,
                    Locality = locality,
                    AddressLine1 = address1,
                    City = city,
                    State = state,
                    LocationTypeTag = "Home",
                    IsDefault = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync();
            }
        }

        private static async Task EnsureSubscriptionAndInvoicesAsync(ApplicationDbContext context, int tenantId, bool isOverdue)
        {
            var plan = await context.SubscriptionPlans.FirstOrDefaultAsync(p => p.PlanId == 1);
            if (plan == null)
            {
                plan = new SubscriptionPlan
                {
                    PlanId = 1,
                    PlanName = "Starter",
                    Description = "Neighborhood shop digitisation",
                    MonthlyPrice = 999m,
                    AnnualPrice = 9999m,
                    IsActive = true
                };
                context.SubscriptionPlans.Add(plan);
                await context.SaveChangesAsync();
            }

            var sub = await context.TenantSubscriptions
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId);

            if (sub == null)
            {
                sub = new TenantSubscription
                {
                    TenantId = tenantId,
                    PlanId = plan.PlanId,
                    StartDate = DateTime.UtcNow.AddMonths(-1),
                    EndDate = DateTime.UtcNow.AddMonths(1),
                    Status = isOverdue ? TenantSubscriptionStatus.PastDue : TenantSubscriptionStatus.Active,
                    AutoRenew = true
                };
                context.TenantSubscriptions.Add(sub);
                await context.SaveChangesAsync();
            }

            var invNum = isOverdue ? $"INV-2026-PATEL-10" : $"INV-2026-T{tenantId}-01";
            var existingInv = await context.PlatformInvoices
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(i => i.InvoiceNumber == invNum);

            if (existingInv == null)
            {
                var invoice = new PlatformInvoice
                {
                    TenantId = tenantId,
                    InvoiceNumber = invNum,
                    BillingPeriodStart = DateTime.UtcNow.AddMonths(-1),
                    BillingPeriodEnd = DateTime.UtcNow,
                    SubTotalAmount = 999m,
                    TaxRate = 18m,
                    TaxAmount = 179.82m,
                    TotalAmount = 1178.82m,
                    Status = isOverdue ? PlatformInvoiceStatus.Overdue : PlatformInvoiceStatus.Paid,
                    DueDate = isOverdue ? DateTime.UtcNow.AddDays(-15) : DateTime.UtcNow.AddDays(15),
                    PaidAt = isOverdue ? null : DateTime.UtcNow.AddDays(-20),
                    CreatedAt = DateTime.UtcNow.AddDays(-25)
                };

                invoice.Items.Add(new PlatformInvoiceItem
                {
                    Description = isOverdue ? "Overdue Platform SaaS Subscription - October 2026" : "Standard Multi-Tenant SaaS Monthly Fee",
                    Quantity = 1,
                    UnitPrice = 999m,
                    Amount = 999m
                });

                context.PlatformInvoices.Add(invoice);
                await context.SaveChangesAsync();
            }
        }

        private static async Task SeedKiranaCatalogAsync(ApplicationDbContext context, int tenantId)
        {
            var catVeg = await EnsureCategoryAsync(context, tenantId, "Fresh Vegetables & Fruits");
            var catDairy = await EnsureCategoryAsync(context, tenantId, "Dairy, Bread & Eggs");
            var catAtta = await EnsureCategoryAsync(context, tenantId, "Atta, Rice & Dal");
            var catOil = await EnsureCategoryAsync(context, tenantId, "Oils, Ghee & Masalas");
            var catSnacks = await EnsureCategoryAsync(context, tenantId, "Snacks & Munchies");

            await EnsureProductAsync(context, tenantId, catVeg.CategoryId,
                name: "Farm Fresh Hybrid Tomatoes",
                sku: "VEG-TOM-01",
                description: "Locally sourced juicy and ripe hybrid tomatoes. Ideal for everyday Indian curries, gravies, and fresh salads.",
                industry: IndustryType.KiranaGrocery,
                basePrice: 38m,
                costPrice: 22m,
                taxPercentage: 0m,
                industryJson: JsonSerializer.Serialize(new
                {
                    WeightUnit = "kg",
                    PackSize = "1 kg",
                    IsPerishable = true,
                    ShelfLifeDays = 4,
                    IsOrganic = false
                }),
                variantPrice: 38m,
                variantSalePrice: 35m,
                variantCostPrice: 22m,
                variantInventory: 85,
                imageUrls: new[] { "https://images.unsplash.com/photo-1592924357228-91a4daadcfea?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catDairy.CategoryId,
                name: "Amul Taaza Homogenised Toned Milk",
                sku: "DRY-AML-01",
                description: "Pasteurised and homogenised toned milk with 3.0% fat and 8.5% SNF. Wholesome and nutritious for daily tea and breakfast.",
                industry: IndustryType.KiranaGrocery,
                basePrice: 54m,
                costPrice: 48m,
                taxPercentage: 0m,
                industryJson: JsonSerializer.Serialize(new
                {
                    WeightUnit = "L",
                    PackSize = "1 Litre",
                    IsPerishable = true,
                    ShelfLifeDays = 3,
                    FatContent = "3.0%"
                }),
                variantPrice: 54m,
                variantSalePrice: 52m,
                variantCostPrice: 48m,
                variantInventory: 120,
                imageUrls: new[] { "https://images.unsplash.com/photo-1550583724-b2692b85b150?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catAtta.CategoryId,
                name: "Aashirvaad Superior MP Shudh Chakki Atta",
                sku: "GRN-ASH-05",
                description: "100% whole wheat flour stone ground from golden MP grains. Makes rotis that remain soft and fluffy for hours.",
                industry: IndustryType.KiranaGrocery,
                basePrice: 245m,
                costPrice: 205m,
                taxPercentage: 5m,
                industryJson: JsonSerializer.Serialize(new
                {
                    WeightUnit = "kg",
                    PackSize = "5 kg",
                    GrainType = "Whole Wheat",
                    IsOrganic = false
                }),
                variantPrice: 245m,
                variantSalePrice: 229m,
                variantCostPrice: 205m,
                variantInventory: 45,
                imageUrls: new[] { "https://images.unsplash.com/photo-1586201375761-83865001e31c?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catOil.CategoryId,
                name: "Fortune Sunlite Refined Sunflower Oil",
                sku: "OIL-FRT-01",
                description: "Light and healthy refined sunflower oil enriched with Vitamins A & D. High smoke point suitable for deep frying and sautéing.",
                industry: IndustryType.KiranaGrocery,
                basePrice: 155m,
                costPrice: 130m,
                taxPercentage: 5m,
                industryJson: JsonSerializer.Serialize(new
                {
                    WeightUnit = "L",
                    PackSize = "1 Litre Pouch",
                    OilType = "Sunflower"
                }),
                variantPrice: 155m,
                variantSalePrice: 142m,
                variantCostPrice: 130m,
                variantInventory: 60,
                imageUrls: new[] { "https://images.unsplash.com/photo-1474979266404-7eaacbcd87c5?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catSnacks.CategoryId,
                name: "Haldiram's Nagpur Aloo Bhujia",
                sku: "SNK-HLD-01",
                description: "Crispy and spicy potato mint sev namkeen. The perfect companion for evening chai and house gatherings.",
                industry: IndustryType.KiranaGrocery,
                basePrice: 110m,
                costPrice: 82m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    WeightUnit = "g",
                    PackSize = "400 g",
                    DietaryType = "Vegetarian",
                    SpicyLevel = "Medium"
                }),
                variantPrice: 110m,
                variantSalePrice: 98m,
                variantCostPrice: 82m,
                variantInventory: 90,
                imageUrls: new[] { "https://images.unsplash.com/photo-1566478989037-eec170784d0b?auto=format&fit=crop&w=600&q=80" });
        }

        private static async Task SeedFashionCatalogAsync(ApplicationDbContext context, int tenantId)
        {
            var catMen = await EnsureCategoryAsync(context, tenantId, "Men's Formal & Casual");
            var catWomen = await EnsureCategoryAsync(context, tenantId, "Women's Ethnic & Fusion");
            var catDenim = await EnsureCategoryAsync(context, tenantId, "Denim & Streetwear");

            await EnsureProductAsync(context, tenantId, catMen.CategoryId,
                name: "Pure French Linen Casual Shirt",
                sku: "FSH-SH-NVY",
                description: "Woven from 100% Normandy flax. Breathable, relaxed-fit linen shirt styled with a classic spread collar and chest pocket.",
                industry: IndustryType.ClothingFashion,
                basePrice: 1899m,
                costPrice: 920m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "100% Linen",
                    FitType = "Slim Fit",
                    CareInstruction = "Machine Wash Cold",
                    Gender = "Men",
                    AvailableSizes = new[] { "S", "M", "L", "XL" },
                    Colors = new[] { "Navy Blue", "Olive Green", "Beige" }
                }),
                variantPrice: 1899m,
                variantSalePrice: 1499m,
                variantCostPrice: 920m,
                variantInventory: 35,
                imageUrls: new[] { "https://images.unsplash.com/photo-1602810318383-e386cc2a3ccf?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catWomen.CategoryId,
                name: "Handcrafted Anarkali Embroidered Kurta Set",
                sku: "FSH-KUR-EMR",
                description: "Exquisite emerald green Chanderi silk Anarkali featuring detailed zari embroidery on yoke and cuffs. Includes matching pants and organza dupatta.",
                industry: IndustryType.ClothingFashion,
                basePrice: 3499m,
                costPrice: 1750m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "Chanderi Silk",
                    Occasion = "Festive & Wedding",
                    IncludesDupatta = true,
                    Gender = "Women",
                    AvailableSizes = new[] { "XS", "S", "M", "L", "XL" }
                }),
                variantPrice: 3499m,
                variantSalePrice: 2899m,
                variantCostPrice: 1750m,
                variantInventory: 20,
                imageUrls: new[] { "https://images.unsplash.com/photo-1610030469983-98e550d6193c?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catDenim.CategoryId,
                name: "Vintage Washed Denim Trucker Jacket",
                sku: "FSH-JKT-VNT",
                description: "Classic 13.5 oz rigid denim trucker jacket with authentic vintage fade, copper shank buttons, and dual chest flap pockets.",
                industry: IndustryType.ClothingFashion,
                basePrice: 2999m,
                costPrice: 1400m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "100% Cotton Denim",
                    FitType = "Regular Fit",
                    Gender = "Unisex",
                    WashType = "Acid Vintage Wash",
                    AvailableSizes = new[] { "M", "L", "XL" }
                }),
                variantPrice: 2999m,
                variantSalePrice: 2499m,
                variantCostPrice: 1400m,
                variantInventory: 18,
                imageUrls: new[] { "https://images.unsplash.com/photo-1576995853123-5a10305d93c0?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catMen.CategoryId,
                name: "Classic Supima Cotton Polo",
                sku: "FSH-POL-WHT",
                description: "Super soft extra-long staple Supima cotton polo. Retains crisp color and shape even after multiple washes.",
                industry: IndustryType.ClothingFashion,
                basePrice: 1299m,
                costPrice: 610m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "100% Supima Cotton",
                    Collar = "Ribbed Polo Collar",
                    Gender = "Men",
                    AvailableSizes = new[] { "S", "M", "L", "XL" }
                }),
                variantPrice: 1299m,
                variantSalePrice: 999m,
                variantCostPrice: 610m,
                variantInventory: 40,
                imageUrls: new[] { "https://images.unsplash.com/photo-1581655353564-df123a1eb820?auto=format&fit=crop&w=600&q=80" });
        }

        private static async Task SeedRestaurantCatalogAsync(ApplicationDbContext context, int tenantId)
        {
            var catMain = await EnsureCategoryAsync(context, tenantId, "Chef's Main Course");
            var catBiryani = await EnsureCategoryAsync(context, tenantId, "Dum Biryani & Rice");
            var catBreads = await EnsureCategoryAsync(context, tenantId, "Tandoori Breads");
            var catDesserts = await EnsureCategoryAsync(context, tenantId, "Desserts & Beverages");

            await EnsureProductAsync(context, tenantId, catMain.CategoryId,
                name: "Paneer Tikka Butter Masala",
                sku: "FDL-PAN-01",
                description: "Char-grilled fresh cottage cheese cubes simmered in a velvety tomato-cashew gravy with dried fenugreek leaves.",
                industry: IndustryType.FoodRestaurant,
                basePrice: 340m,
                costPrice: 140m,
                taxPercentage: 5m,
                industryJson: JsonSerializer.Serialize(new
                {
                    IsVegetarian = true,
                    PreparationTimeMinutes = 20,
                    SpiceLevel = "Medium",
                    Calories = 480,
                    ServingSize = "2 Persons",
                    Customizations = new[] { "Less Spicy", "Extra Gravy", "Jain Friendly" }
                }),
                variantPrice: 340m,
                variantSalePrice: 310m,
                variantCostPrice: 140m,
                variantInventory: 999,
                imageUrls: new[] { "https://images.unsplash.com/photo-1631452180519-c014fe946bc7?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catBiryani.CategoryId,
                name: "Hyderabadi Chicken Dum Biryani",
                sku: "FDL-BRY-01",
                description: "Layers of fragrant long-grain basmati rice and marinated chicken cooked slowly on charcoal dum. Served with Burani raita and mirchi ka salan.",
                industry: IndustryType.FoodRestaurant,
                basePrice: 380m,
                costPrice: 165m,
                taxPercentage: 5m,
                industryJson: JsonSerializer.Serialize(new
                {
                    IsVegetarian = false,
                    PreparationTimeMinutes = 25,
                    SpiceLevel = "Spicy",
                    Calories = 650,
                    ServingSize = "1-2 Persons",
                    Accompaniments = new[] { "Mirchi Ka Salan", "Burani Raita" }
                }),
                variantPrice: 380m,
                variantSalePrice: 349m,
                variantCostPrice: 165m,
                variantInventory: 999,
                imageUrls: new[] { "https://images.unsplash.com/photo-1563379091339-03b21ab4a4f8?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catBreads.CategoryId,
                name: "Butter Garlic Naan (2 Pieces)",
                sku: "FDL-NAN-01",
                description: "Hand-stretched leavened flatbread topped with minced garlic and coriander, baked golden inside an authentic clay tandoor.",
                industry: IndustryType.FoodRestaurant,
                basePrice: 90m,
                costPrice: 28m,
                taxPercentage: 5m,
                industryJson: JsonSerializer.Serialize(new
                {
                    IsVegetarian = true,
                    PreparationTimeMinutes = 10,
                    SpiceLevel = "Mild",
                    Portion = "2 Pieces"
                }),
                variantPrice: 90m,
                variantSalePrice: 85m,
                variantCostPrice: 28m,
                variantInventory: 999,
                imageUrls: new[] { "https://images.unsplash.com/photo-1601050690597-df0568f70950?auto=format&fit=crop&w=600&q=80" });

            await EnsureProductAsync(context, tenantId, catDesserts.CategoryId,
                name: "Warm Shahi Gulab Jamun (2 Pieces)",
                sku: "FDL-DS-01",
                description: "Soft khoya dumplings fried to a golden hue and soaked in warm saffron-cardamom syrup. Garnished with pistachio slivers.",
                industry: IndustryType.FoodRestaurant,
                basePrice: 120m,
                costPrice: 42m,
                taxPercentage: 5m,
                industryJson: JsonSerializer.Serialize(new
                {
                    IsVegetarian = true,
                    PreparationTimeMinutes = 5,
                    SpiceLevel = "Sweet",
                    Portion = "2 Pieces"
                }),
                variantPrice: 120m,
                variantSalePrice: 110m,
                variantCostPrice: 42m,
                variantInventory: 999,
                imageUrls: new[] { "https://images.unsplash.com/photo-1541781774459-bb2af2f05b55?auto=format&fit=crop&w=600&q=80" });
        }

        private static async Task<Category> EnsureCategoryAsync(ApplicationDbContext context, int tenantId, string name)
        {
            var cat = await context.Category
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Name == name);

            if (cat == null)
            {
                cat = new Category
                {
                    TenantId = tenantId,
                    Name = name
                };
                context.Category.Add(cat);
                await context.SaveChangesAsync();
            }

            return cat;
        }

        private static async Task EnsureProductAsync(
            ApplicationDbContext context,
            int tenantId,
            int categoryId,
            string name,
            string sku,
            string description,
            IndustryType industry,
            decimal basePrice,
            decimal costPrice,
            decimal taxPercentage,
            string industryJson,
            decimal variantPrice,
            decimal variantSalePrice,
            decimal variantCostPrice,
            int variantInventory,
            string[] imageUrls,
            int? subcategoryId = null,
            string? gender = null)
        {
            var product = await context.Product
                .IgnoreQueryFilters()
                .Include(p => p.ProductVariants)
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.SKU == sku);

            if (product == null)
            {
                product = new Product
                {
                    TenantId = tenantId,
                    CategoryId = categoryId,
                    SubcategoryId = subcategoryId,
                    Gender = gender,
                    Name = name,
                    SKU = sku,
                    Description = description,
                    IndustryType = industry,
                    BasePrice = basePrice,
                    CostPrice = costPrice,
                    TaxPercentage = taxPercentage,
                    IsActive = true,
                    IndustryAttributesJson = industryJson,
                    ListedOn = DateTime.UtcNow.AddDays(-10),
                    ListedBy = "Merchant"
                };

                var variant = new ProductVariant
                {
                    VariantSKU = $"{sku}-V1",
                    VariantName = "Standard",
                    Price = variantPrice,
                    SalePrice = variantSalePrice,
                    CostPrice = variantCostPrice,
                    Inventory = variantInventory,
                    Image = imageUrls.ToList()
                };

                product.ProductVariants.Add(variant);
                context.Product.Add(product);
                await context.SaveChangesAsync();
            }
            else
            {
                bool modified = false;
                if (product.SubcategoryId == null && subcategoryId != null)
                {
                    product.SubcategoryId = subcategoryId;
                    modified = true;
                }
                if (product.Gender == null && gender != null)
                {
                    product.Gender = gender;
                    modified = true;
                }
                if (modified)
                {
                    await context.SaveChangesAsync();
                }
            }
        }

        private static async Task SeedOrdersAsync(ApplicationDbContext context, int tenantId, int customerId)
        {
            var existingOrders = await context.Order
                .IgnoreQueryFilters()
                .Where(o => o.TenantId == tenantId)
                .AnyAsync();

            if (existingOrders) return;

            var products = await context.Product
                .IgnoreQueryFilters()
                .Include(p => p.ProductVariants)
                .Where(p => p.TenantId == tenantId)
                .Take(3)
                .ToListAsync();

            if (products.Count == 0) return;

            var p1 = products[0];
            var v1 = p1.ProductVariants.FirstOrDefault();

            // Order 1: Delivered (Yesterday)
            var order1 = new Order
            {
                TenantId = tenantId,
                CustomerId = customerId,
                OrderDate = DateTime.UtcNow.AddDays(-2),
                Subtotal = (v1?.SalePrice ?? p1.BasePrice) * 2,
                ShippingCost = 30m,
                Tax = ((v1?.SalePrice ?? p1.BasePrice) * 2) * (p1.TaxPercentage / 100m),
                Discount = 0m,
                TotalCostOfGoods = (v1?.CostPrice ?? p1.CostPrice) * 2,
                Status = "Delivered",
                DeliveryAddress = "Flat 402, Sunrise Residency, Whitefield, Bengaluru - 560066",
                Currency = "INR",
                IsSuccess = true,
                DeliveredAt = DateTime.UtcNow.AddDays(-1)
            };
            order1.Total = order1.Subtotal + order1.ShippingCost + order1.Tax - order1.Discount;

            order1.OrderItems.Add(new OrderItem
            {
                ProductId = p1.ProductId,
                ProductVariantId = v1?.ProductVariantId,
                ProductName = p1.Name,
                VariantName = v1?.VariantName ?? "Standard",
                Quantity = 2,
                Price = v1?.SalePrice ?? p1.BasePrice,
                UnitCostPrice = v1?.CostPrice ?? p1.CostPrice,
                TotalPrice = (v1?.SalePrice ?? p1.BasePrice) * 2,
                TaxPercentage = p1.TaxPercentage
            });

            context.Order.Add(order1);

            // Order 2: Delivered (Today)
            if (products.Count > 1)
            {
                var p2 = products[1];
                var v2 = p2.ProductVariants.FirstOrDefault();

                var order2 = new Order
                {
                    TenantId = tenantId,
                    CustomerId = customerId,
                    OrderDate = DateTime.UtcNow.AddHours(-6),
                    Subtotal = (v2?.SalePrice ?? p2.BasePrice),
                    ShippingCost = 0m,
                    Tax = (v2?.SalePrice ?? p2.BasePrice) * (p2.TaxPercentage / 100m),
                    Discount = 0m,
                    TotalCostOfGoods = (v2?.CostPrice ?? p2.CostPrice),
                    Status = "Delivered",
                    DeliveryAddress = "Flat 402, Sunrise Residency, Whitefield, Bengaluru - 560066",
                    Currency = "INR",
                    IsSuccess = true,
                    DeliveredAt = DateTime.UtcNow.AddHours(-1)
                };
                order2.Total = order2.Subtotal + order2.ShippingCost + order2.Tax - order2.Discount;

                order2.OrderItems.Add(new OrderItem
                {
                    ProductId = p2.ProductId,
                    ProductVariantId = v2?.ProductVariantId,
                    ProductName = p2.Name,
                    VariantName = v2?.VariantName ?? "Standard",
                    Quantity = 1,
                    Price = v2?.SalePrice ?? p2.BasePrice,
                    UnitCostPrice = v2?.CostPrice ?? p2.CostPrice,
                    TotalPrice = v2?.SalePrice ?? p2.BasePrice,
                    TaxPercentage = p2.TaxPercentage
                });

                context.Order.Add(order2);
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedDemoBookingsAsync(ApplicationDbContext context, int consultantUserId, List<StoreRequest> storeRequests)
        {
            var existing = await context.DemoBookings.AnyAsync();
            if (existing) return;

            var req1Id = storeRequests.Count > 0 ? storeRequests[0].StoreRequestId : 1;
            var req2Id = storeRequests.Count > 1 ? storeRequests[1].StoreRequestId : req1Id;
            var req3Id = storeRequests.Count > 2 ? storeRequests[2].StoreRequestId : req1Id;

            context.DemoBookings.AddRange(
                new DemoBooking
                {
                    StoreRequestId = req1Id,
                    ScheduledDate = DateTime.UtcNow.Date.AddDays(1),
                    ScheduledStartTime = new TimeSpan(11, 0, 0),
                    ScheduledEndTime = new TimeSpan(11, 45, 0),
                    MeetingFormat = "GoogleMeet",
                    MeetingLink = "https://meet.google.com/raj-kirana-demo",
                    Status = DemoBookingStatus.Scheduled,
                    ConsultantUserId = consultantUserId,
                    OutcomeNotes = "Kirana owner inquiring about Quick-Commerce inventory flow and local delivery radius.",
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                },
                new DemoBooking
                {
                    StoreRequestId = req2Id,
                    ScheduledDate = DateTime.UtcNow.Date.AddDays(-1),
                    ScheduledStartTime = new TimeSpan(15, 0, 0),
                    ScheduledEndTime = new TimeSpan(15, 45, 0),
                    MeetingFormat = "GoogleMeet",
                    MeetingLink = "https://meet.google.com/fashor-demo-call",
                    Status = DemoBookingStatus.Completed,
                    ConsultantUserId = consultantUserId,
                    OutcomeNotes = "Reviewed FASHOR apparel template. Merchant very satisfied with size-matrix and high-res gallery. Ready to launch.",
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },
                new DemoBooking
                {
                    StoreRequestId = req3Id,
                    ScheduledDate = DateTime.UtcNow.Date.AddDays(-2),
                    ScheduledStartTime = new TimeSpan(16, 30, 0),
                    ScheduledEndTime = new TimeSpan(17, 15, 0),
                    MeetingFormat = "GoogleMeet",
                    MeetingLink = "https://meet.google.com/foodly-bistro-demo",
                    Status = DemoBookingStatus.Completed,
                    ConsultantUserId = consultantUserId,
                    OutcomeNotes = "Demonstrated Veg/Non-Veg indicators and instant order buzzer. Merchant approved FOODLY template onboarding.",
                    CreatedAt = DateTime.UtcNow.AddDays(-4)
                }
            );

            await context.SaveChangesAsync();
        }

        private static async Task<List<StoreRequest>> SeedStoreRequestsAsync(ApplicationDbContext context, int adminUserId)
        {
            var existing = await context.StoreRequests.ToListAsync();
            if (existing.Count > 0) return existing;

            var req1 = new StoreRequest
            {
                ReferenceNumber = "APP-2026-901",
                BusinessName = "Sharma Sweets & Namkeen",
                BusinessCategory = "Kirana / Food",
                TaxIdOrRegistrationNumber = "07AAAAA0000A1Z5",
                BusinessAddress = "Johari Bazaar, Jaipur, Rajasthan",
                OwnerFirstName = "Suresh",
                OwnerLastName = "Sharma",
                ContactEmail = "suresh.sweets@example.com",
                ContactPhone = "+91 98111 22233",
                DesiredSlug = "sharma-sweets",
                BusinessDescription = "Heritage sweet and savory shop looking to sell authentic Rajasthani namkeen across India.",
                Status = StoreRequestStatus.Pending,
                InquiryNotes = "Interested in automated shipping integration and COD order protection.",
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            };

            var req2 = new StoreRequest
            {
                ReferenceNumber = "APP-2026-902",
                BusinessName = "Urban Stitch Designer Studio",
                BusinessCategory = "Clothing / Fashion",
                TaxIdOrRegistrationNumber = "27BBBBB1111B2Z6",
                BusinessAddress = "Bandra West, Mumbai, Maharashtra",
                OwnerFirstName = "Pooja",
                OwnerLastName = "Singhania",
                ContactEmail = "pooja.stitch@example.com",
                ContactPhone = "+91 98222 33344",
                DesiredSlug = "urban-stitch",
                BusinessDescription = "Contemporary fusion couture label with custom bridal embroidery and luxury pret wear.",
                Status = StoreRequestStatus.Pending,
                InquiryNotes = "Needs custom domain assignment and high-resolution lookbook support.",
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };

            var req3 = new StoreRequest
            {
                ReferenceNumber = "APP-2026-903",
                BusinessName = "Fresh Farm Organics",
                BusinessCategory = "Kirana / Grocery",
                TaxIdOrRegistrationNumber = "29CCCCC2222C3Z7",
                BusinessAddress = "Koramangala 4th Block, Bengaluru, Karnataka",
                OwnerFirstName = "Mohan",
                OwnerLastName = "Lal",
                ContactEmail = "mohan.organics@example.com",
                ContactPhone = "+91 98333 44455",
                DesiredSlug = "fresh-farm-organics",
                BusinessDescription = "Farm-to-table organic produce and chemical-free whole grains.",
                Status = StoreRequestStatus.Approved,
                AssignedAdminUserId = adminUserId,
                ReviewedByUserId = adminUserId,
                ReviewedAt = DateTime.UtcNow.AddHours(-12),
                AdminNotes = "Approved during consultation call. Configured with FreshMart template.",
                CreatedAt = DateTime.UtcNow.AddDays(-4)
            };

            context.StoreRequests.AddRange(req1, req2, req3);
            await context.SaveChangesAsync();

            return new List<StoreRequest> { req1, req2, req3 };
        }

        private static async Task EnsureSQLiteSchemaUpToDateAsync(ApplicationDbContext context)
        {
            if (context.Database.IsSqlite())
            {
                var alterStatements = new[]
                {
                    "ALTER TABLE Tenants ADD COLUMN CustomDomain TEXT;",
                    "ALTER TABLE Tenants ADD COLUMN IsCnameVerified INTEGER NOT NULL DEFAULT 0;",
                    "ALTER TABLE Tenants ADD COLUMN SslStatus TEXT DEFAULT 'PendingDnsVerification';",
                    "ALTER TABLE Tenants ADD COLUMN LastDnsCheckAt TEXT;",
                    "ALTER TABLE Tenants ADD COLUMN DnsVerificationDetails TEXT;",
                    "ALTER TABLE Tenants ADD COLUMN ExpectedCnameTarget TEXT DEFAULT 'domains.dukaanonline.com';",
                    "ALTER TABLE Tenants ADD COLUMN SuspendedAt TEXT;",
                    "ALTER TABLE Tenants ADD COLUMN SuspensionReason TEXT;",
                    "ALTER TABLE Tenants ADD COLUMN SuspensionNotes TEXT;",
                    "ALTER TABLE Tenants ADD COLUMN SuspendedByUserId INTEGER;",
                    "ALTER TABLE TenantAuditLogs ADD COLUMN PreviousStateJson TEXT;",
                    "ALTER TABLE TenantAuditLogs ADD COLUMN NewStateJson TEXT;",
                    "ALTER TABLE Product ADD COLUMN SubcategoryId INTEGER;",
                    "ALTER TABLE Product ADD COLUMN Gender TEXT;",
                    "ALTER TABLE StoreRequests ADD COLUMN SelectedSellingCategoriesJson TEXT;",
                    "ALTER TABLE StoreRequests ADD COLUMN LogoUrl TEXT;",
                    @"CREATE TABLE IF NOT EXISTS FashionCategories (
                        CategoryId INTEGER PRIMARY KEY AUTOINCREMENT,
                        CategoryName TEXT NOT NULL,
                        Slug TEXT NOT NULL,
                        ParentCategoryId INTEGER NULL,
                        Icon TEXT NULL,
                        ImageUrl TEXT NULL,
                        Description TEXT NULL,
                        DisplayOrder INTEGER NOT NULL DEFAULT 0,
                        IsActive INTEGER NOT NULL DEFAULT 1,
                        FilterConfigJson TEXT NULL
                    );",
                    @"CREATE TABLE IF NOT EXISTS StoreCategories (
                        StoreCategoryId INTEGER PRIMARY KEY AUTOINCREMENT,
                        TenantId INTEGER NOT NULL,
                        CategoryId INTEGER NOT NULL,
                        CreatedAt TEXT NOT NULL
                    );",
                    @"CREATE TABLE IF NOT EXISTS TenantAuditLogs (
                        AuditLogId INTEGER PRIMARY KEY AUTOINCREMENT,
                        TenantId INTEGER NOT NULL,
                        ActorUserId INTEGER NOT NULL,
                        Action TEXT NOT NULL,
                        Details TEXT NULL,
                        IpAddress TEXT NULL,
                        PreviousStateJson TEXT NULL,
                        NewStateJson TEXT NULL,
                        CreatedAt TEXT NOT NULL
                    );"
                };

                foreach (var sql in alterStatements)
                {
                    try
                    {
                        await context.Database.ExecuteSqlRawAsync(sql);
                    }
                    catch
                    {
                        // Column or table already exists; safely proceed
                    }
                }
            }
        }

        private static async Task SeedFashionHierarchyAndStoreCategoriesAsync(ApplicationDbContext context, int fashorTenantId, int styleThreadTenantId)
        {
            async Task<FashionCategory> EnsureFashionCatAsync(string name, string slug, int? parentId, string? icon, string? desc, int order)
            {
                var existing = await context.FashionCategories.FirstOrDefaultAsync(c => c.Slug == slug);
                if (existing == null)
                {
                    existing = new FashionCategory
                    {
                        CategoryName = name,
                        Slug = slug,
                        ParentCategoryId = parentId,
                        Icon = icon,
                        Description = desc,
                        DisplayOrder = order,
                        IsActive = true
                    };
                    context.FashionCategories.Add(existing);
                    await context.SaveChangesAsync();
                }
                return existing;
            }

            // Top categories under Fashion
            var catWomen = await EnsureFashionCatAsync("Women", "women", null, "FaFemale", "Dresses, tops, kurtis, sarees, skirts and ethnic couture", 1);
            var catMen = await EnsureFashionCatAsync("Men", "men", null, "FaMale", "Shirts, t-shirts, denim, jackets, ethnic and formal menswear", 2);
            var catKids = await EnsureFashionCatAsync("Kids", "kids", null, "FaChild", "Apparel, footwear and school wear for boys and girls", 3);
            var catBaby = await EnsureFashionCatAsync("Baby Clothing", "baby-clothing", null, "FaBaby", "Infant and newborn soft cotton rompers, sets and swaddles", 4);
            var catSports = await EnsureFashionCatAsync("Sportswear & Activewear", "sportswear", null, "FaRunning", "Gym wear, running, yoga, track pants and performance gear", 5);
            var catUnisex = await EnsureFashionCatAsync("Unisex", "unisex", null, "FaUserFriends", "Contemporary streetwear, oversized hoodies, tees and neutrals", 6);
            var catEthnic = await EnsureFashionCatAsync("Ethnic & Traditional Wear", "ethnic-wear", null, "FaGem", "Handcrafted kurtas, lehengas, sarees, zardozi and bridal sets", 7);
            var catWestern = await EnsureFashionCatAsync("Western Wear", "western-wear", null, "FaTshirt", "Tailored trousers, casual blazers, denim and daily wear", 8);
            var catInner = await EnsureFashionCatAsync("Innerwear & Sleepwear", "innerwear", null, "FaBed", "Breathable essentials, lounge pants and nightwear", 9);
            var catFootwear = await EnsureFashionCatAsync("Footwear", "footwear", null, "FaShoePrints", "Artisanal juttis, sneakers, formal shoes and sandals", 10);
            var catAcc = await EnsureFashionCatAsync("Fashion Accessories", "accessories", null, "FaGlasses", "Stoles, jewelry, dupattas, belts, bags and sunglasses", 11);

            // Subcategories under Women
            await EnsureFashionCatAsync("Dresses", "women-dresses", catWomen.CategoryId, "FaFemale", "Flowing maxi dresses, midi silhouettes and cocktail gowns", 1);
            await EnsureFashionCatAsync("Tops & T-Shirts", "women-tops-tshirts", catWomen.CategoryId, "FaTshirt", "Casual tees, crop tops, formal blouses and shirts", 2);
            await EnsureFashionCatAsync("Jeans & Trousers", "women-jeans-trousers", catWomen.CategoryId, "FaTshirt", "High-waist denim, wide-leg trousers and cotton pants", 3);
            await EnsureFashionCatAsync("Kurtis & Ethnic Wear", "women-kurtis-ethnic", catWomen.CategoryId, "FaGem", "Lucknowi chikankari, silk kurtis and palazzo sets", 4);
            await EnsureFashionCatAsync("Sarees", "women-sarees", catWomen.CategoryId, "FaGem", "Banarasi, Katan, Chanderi and pure silk handloom drapes", 5);
            await EnsureFashionCatAsync("Skirts", "women-skirts", catWomen.CategoryId, "FaFemale", "Pleated midi skirts, flared ethnic skirts and A-lines", 6);
            await EnsureFashionCatAsync("Jackets & Coats", "women-jackets-coats", catWomen.CategoryId, "FaTshirt", "Tailored blazers, shrugs, trench coats and denim jackets", 7);
            await EnsureFashionCatAsync("Activewear", "women-activewear", catWomen.CategoryId, "FaRunning", "Sports bras, yoga tights and athletic jackets", 8);

            // Subcategories under Men
            await EnsureFashionCatAsync("Shirts", "men-shirts", catMen.CategoryId, "FaTshirt", "Crisp cotton formals, pure linen casuals and resort shirts", 1);
            await EnsureFashionCatAsync("T-Shirts", "men-tshirts", catMen.CategoryId, "FaTshirt", "Supima crewnecks, polo shirts and graphic streetwear tees", 2);
            await EnsureFashionCatAsync("Jeans & Trousers", "men-jeans-trousers", catMen.CategoryId, "FaTshirt", "Slim-fit jeans, chinos and pleated trousers", 3);
            await EnsureFashionCatAsync("Ethnic Wear", "men-ethnic-wear", catMen.CategoryId, "FaGem", "Silk kurtas, Nehru jackets, sherwanis and dhoti sets", 4);
            await EnsureFashionCatAsync("Jackets", "men-jackets", catMen.CategoryId, "FaTshirt", "Denim trucker jackets, bombers and tailored blazers", 5);
            await EnsureFashionCatAsync("Shorts", "men-shorts", catMen.CategoryId, "FaTshirt", "Chino shorts, active shorts and lounge shorts", 6);
            await EnsureFashionCatAsync("Activewear", "men-activewear", catMen.CategoryId, "FaRunning", "Dry-fit tees, training track pants and hoodies", 7);

            // Subcategories under Kids
            await EnsureFashionCatAsync("Boys Clothing", "kids-boys-clothing", catKids.CategoryId, "FaChild", "Shirts, t-shirts, jeans and festive ethnic kurtas", 1);
            await EnsureFashionCatAsync("Girls Clothing", "kids-girls-clothing", catKids.CategoryId, "FaChild", "Frocks, lehengas, tops and festive skirts", 2);
            await EnsureFashionCatAsync("Baby Clothing", "kids-baby-clothing", catKids.CategoryId, "FaBaby", "Onesies, organic cotton sleep suits and dungarees", 3);
            await EnsureFashionCatAsync("Kids Footwear", "kids-footwear", catKids.CategoryId, "FaShoePrints", "Sandals, school shoes and light-up sneakers", 4);
            await EnsureFashionCatAsync("School Wear", "kids-school-wear", catKids.CategoryId, "FaChild", "Uniform shirts, shorts, skirts and winter cardigans", 5);

            // Subcategories under Sportswear & Activewear
            await EnsureFashionCatAsync("Gym Wear", "sportswear-gym-wear", catSports.CategoryId, "FaRunning", "Performance vests, compression wear and lifting belts", 1);
            await EnsureFashionCatAsync("Running Wear", "sportswear-running-wear", catSports.CategoryId, "FaRunning", "Breathable moisture-wicking tees and reflective running shorts", 2);
            await EnsureFashionCatAsync("Yoga Wear", "sportswear-yoga-wear", catSports.CategoryId, "FaRunning", "Seamless stretch leggings, tops and yoga mats", 3);
            await EnsureFashionCatAsync("Sports T-Shirts", "sportswear-sports-tshirts", catSports.CategoryId, "FaRunning", "Engineered mesh tees with anti-odor tech", 4);
            await EnsureFashionCatAsync("Track Pants", "sportswear-track-pants", catSports.CategoryId, "FaRunning", "Tapered joggers, athletic joggers and warmups", 5);
            await EnsureFashionCatAsync("Sports Shoes", "sportswear-sports-shoes", catSports.CategoryId, "FaShoePrints", "Cushioned road running shoes and gym training trainers", 6);

            // Seed Store Selling Categories for fashorTenantId
            var fashorStoreCategories = new[] { catWomen.CategoryId, catEthnic.CategoryId, catWestern.CategoryId, catAcc.CategoryId };
            foreach (var catId in fashorStoreCategories)
            {
                var exists = await context.StoreCategories.AnyAsync(sc => sc.TenantId == fashorTenantId && sc.CategoryId == catId);
                if (!exists)
                {
                    context.StoreCategories.Add(new StoreCategory
                    {
                        TenantId = fashorTenantId,
                        CategoryId = catId,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // Seed Store Selling Categories for styleThreadTenantId
            var styleThreadStoreCategories = new[] { catMen.CategoryId, catSports.CategoryId, catUnisex.CategoryId, catWestern.CategoryId, catFootwear.CategoryId, catAcc.CategoryId };
            foreach (var catId in styleThreadStoreCategories)
            {
                var exists = await context.StoreCategories.AnyAsync(sc => sc.TenantId == styleThreadTenantId && sc.CategoryId == catId);
                if (!exists)
                {
                    context.StoreCategories.Add(new StoreCategory
                    {
                        TenantId = styleThreadTenantId,
                        CategoryId = catId,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedStyleThreadCatalogAsync(ApplicationDbContext context, int tenantId)
        {
            var catLuxury = await EnsureCategoryAsync(context, tenantId, "Men's Luxury Essentials");
            var catDenim = await EnsureCategoryAsync(context, tenantId, "Selvedge Denim & Trousers");
            var catAthletic = await EnsureCategoryAsync(context, tenantId, "Athletic & Performance");
            var catOuterwear = await EnsureCategoryAsync(context, tenantId, "Tailored Outerwear & Blazers");
            var catFootwear = await EnsureCategoryAsync(context, tenantId, "Footwear & Leather Goods");

            // Look up subcategories from FashionCategory for accurate marketplace indexing
            var subShirt = await context.FashionCategories.FirstOrDefaultAsync(c => c.Slug == "men-shirts");
            var subTshirt = await context.FashionCategories.FirstOrDefaultAsync(c => c.Slug == "men-tshirts");
            var subJeans = await context.FashionCategories.FirstOrDefaultAsync(c => c.Slug == "men-jeans-trousers");
            var subJacket = await context.FashionCategories.FirstOrDefaultAsync(c => c.Slug == "men-jackets");
            var subSportsTee = await context.FashionCategories.FirstOrDefaultAsync(c => c.Slug == "sportswear-sports-tshirts");
            var subFootwear = await context.FashionCategories.FirstOrDefaultAsync(c => c.Slug == "footwear");
            var subAcc = await context.FashionCategories.FirstOrDefaultAsync(c => c.Slug == "accessories");

            // 1. Pure French Linen Mandarin Collar Shirt
            await EnsureProductAsync(context, tenantId, catLuxury.CategoryId,
                name: "Pure French Linen Mandarin Collar Shirt",
                sku: "ST-LIN-WHT",
                description: "Handcrafted from 100% Normandy flax. Breathable airy drape, tailored mandarin band collar, and mother-of-pearl buttons.",
                industry: IndustryType.ClothingFashion,
                basePrice: 1899m,
                costPrice: 850m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "100% Normandy Linen",
                    FitType = "Relaxed Tailored",
                    Collar = "Mandarin Band Collar",
                    CareInstruction = "Machine Wash Cold / Line Dry",
                    Gender = "Men",
                    AvailableSizes = new[] { "S", "M", "L", "XL", "XXL" },
                    Colors = new[] { "Optic White", "Sand Beige", "Sage Green" }
                }),
                variantPrice: 1899m,
                variantSalePrice: 1499m,
                variantCostPrice: 850m,
                variantInventory: 45,
                imageUrls: new[] { "https://images.unsplash.com/photo-1602810318383-e386cc2a3ccf?auto=format&fit=crop&w=800&q=80" },
                subcategoryId: subShirt?.CategoryId,
                gender: "Men");

            // 2. Japanese Selvedge Raw Denim Jeans
            await EnsureProductAsync(context, tenantId, catDenim.CategoryId,
                name: "Japanese Selvedge Raw Indigo Denim Jeans",
                sku: "ST-DNM-IND",
                description: "Milled on vintage shuttle looms in Kojima, Japan. 14.5 oz red-line selvedge denim that shapes uniquely to your body with wear.",
                industry: IndustryType.ClothingFashion,
                basePrice: 2999m,
                costPrice: 1200m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "14.5oz Kaihara Raw Selvedge Denim",
                    FitType = "Slim Tapered",
                    Rise = "Mid Rise",
                    CareInstruction = "Soak Cold, Wash Infrequently",
                    Gender = "Men",
                    AvailableSizes = new[] { "30", "32", "34", "36", "38" },
                    Colors = new[] { "Deep Indigo" }
                }),
                variantPrice: 2999m,
                variantSalePrice: 2199m,
                variantCostPrice: 1200m,
                variantInventory: 30,
                imageUrls: new[] { "https://images.unsplash.com/photo-1542272604-780c96856592?auto=format&fit=crop&w=800&q=80" },
                subcategoryId: subJeans?.CategoryId,
                gender: "Men");

            // 3. Minimalist Heavyweight Crewneck T-Shirt
            await EnsureProductAsync(context, tenantId, catLuxury.CategoryId,
                name: "Minimalist Heavyweight Crewneck T-Shirt",
                sku: "ST-TEE-OVS",
                description: "Constructed with 280 GSM premium combed cotton. Drop-shoulder relaxed boxy fit with thick double-stitched collar that never sags.",
                industry: IndustryType.ClothingFashion,
                basePrice: 1299m,
                costPrice: 420m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "280 GSM Heavy Combed Cotton",
                    FitType = "Relaxed Boxy",
                    CareInstruction = "Machine Wash Inside Out",
                    Gender = "Unisex",
                    AvailableSizes = new[] { "XS", "S", "M", "L", "XL", "XXL" },
                    Colors = new[] { "Chalk White", "Onyx Black", "Heather Grey", "Olive" }
                }),
                variantPrice: 1299m,
                variantSalePrice: 899m,
                variantCostPrice: 420m,
                variantInventory: 60,
                imageUrls: new[] { "https://images.unsplash.com/photo-1521572267360-ee0c2909d518?auto=format&fit=crop&w=800&q=80" },
                subcategoryId: subTshirt?.CategoryId,
                gender: "Unisex");

            // 4. AeroTech Dry-Fit Performance Athletic Tee
            await EnsureProductAsync(context, tenantId, catAthletic.CategoryId,
                name: "AeroTech Dry-Fit Performance Athletic Tee",
                sku: "ST-SPT-BLK",
                description: "Ultralight 4-way stretch fabric engineered for intense training. Rapid moisture evaporation with anti-microbial silver ion tech.",
                industry: IndustryType.ClothingFashion,
                basePrice: 1499m,
                costPrice: 480m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "AeroTech Micro-Poly & Spandex Blend",
                    FitType = "Athletic Ergonomic Fit",
                    Activity = "Gym & Cross-Training",
                    Gender = "Men",
                    AvailableSizes = new[] { "S", "M", "L", "XL", "XXL" },
                    Colors = new[] { "Stealth Black", "Navy", "Steel Grey" }
                }),
                variantPrice: 1499m,
                variantSalePrice: 999m,
                variantCostPrice: 480m,
                variantInventory: 50,
                imageUrls: new[] { "https://images.unsplash.com/photo-1581655353564-df123a1eb820?auto=format&fit=crop&w=800&q=80" },
                subcategoryId: subSportsTee?.CategoryId,
                gender: "Men");

            // 5. Tailored Italian Wool Blend Blazer
            await EnsureProductAsync(context, tenantId, catOuterwear.CategoryId,
                name: "Tailored Italian Wool Blend Blazer",
                sku: "ST-BLZ-CH",
                description: "Half-canvassed construction crafted with Italian wool blend. Modern notched lapels, horn buttons, and breathable cupro lining.",
                industry: IndustryType.ClothingFashion,
                basePrice: 5999m,
                costPrice: 2400m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "Italian Super 120s Wool Blend",
                    FitType = "Modern Tailored Fit",
                    CareInstruction = "Dry Clean Only",
                    Gender = "Men",
                    AvailableSizes = new[] { "38R", "40R", "42R", "44R" },
                    Colors = new[] { "Charcoal Melange", "Midnight Navy" }
                }),
                variantPrice: 5999m,
                variantSalePrice: 4499m,
                variantCostPrice: 2400m,
                variantInventory: 15,
                imageUrls: new[] { "https://images.unsplash.com/photo-1507679799987-c73779587ccf?auto=format&fit=crop&w=800&q=80" },
                subcategoryId: subJacket?.CategoryId,
                gender: "Men");

            // 6. Urban Minimalist Nappa Leather Sneakers
            await EnsureProductAsync(context, tenantId, catFootwear.CategoryId,
                name: "Urban Minimalist Nappa Leather Sneakers",
                sku: "ST-FTW-WHT",
                description: "Hand-stitched full-grain Italian Nappa leather sneaker with Italian Margom rubber sole and memory foam cushioned footbed.",
                industry: IndustryType.ClothingFashion,
                basePrice: 3499m,
                costPrice: 1300m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    Material = "Full-Grain Nappa Leather & Rubber Sole",
                    FitType = "True to Size",
                    Gender = "Unisex",
                    AvailableSizes = new[] { "7", "8", "9", "10", "11" },
                    Colors = new[] { "Clean White", "All Black" }
                }),
                variantPrice: 3499m,
                variantSalePrice: 2599m,
                variantCostPrice: 1300m,
                variantInventory: 25,
                imageUrls: new[] { "https://images.unsplash.com/photo-1549298916-b41d501d3772?auto=format&fit=crop&w=800&q=80" },
                subcategoryId: subFootwear?.CategoryId,
                gender: "Unisex");

            // 7. Full-Grain Leather Everyday Weekender Duffle
            await EnsureProductAsync(context, tenantId, catFootwear.CategoryId,
                name: "Full-Grain Leather Everyday Weekender Duffle",
                sku: "ST-ACC-DFL",
                description: "Handcrafted 45L travel duffle made from oiled full-grain buffalo leather. Solid brass hardware and reinforced YKK zippers.",
                industry: IndustryType.ClothingFashion,
                basePrice: 4299m,
                costPrice: 1650m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    Material = "Oiled Full-Grain Leather & Brass Hardware",
                    Capacity = "45 Liters",
                    Gender = "Unisex",
                    Colors = new[] { "Cognac Brown", "Espresso Black" }
                }),
                variantPrice: 4299m,
                variantSalePrice: 3199m,
                variantCostPrice: 1650m,
                variantInventory: 18,
                imageUrls: new[] { "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?auto=format&fit=crop&w=800&q=80" },
                subcategoryId: subAcc?.CategoryId,
                gender: "Unisex");

            // 8. Contemporary Ribbed Knit Merino Cardigan
            await EnsureProductAsync(context, tenantId, catLuxury.CategoryId,
                name: "Contemporary Ribbed Knit Merino Cardigan",
                sku: "ST-KNT-OAT",
                description: "Knit from 100% fine Australian merino wool. Ribbed shawl collar, real horn buttons, and relaxed drape for effortless layering.",
                industry: IndustryType.ClothingFashion,
                basePrice: 2799m,
                costPrice: 950m,
                taxPercentage: 12m,
                industryJson: JsonSerializer.Serialize(new
                {
                    FabricType = "100% Extra-Fine Merino Wool",
                    FitType = "Relaxed Contemporary",
                    CareInstruction = "Hand Wash Cold or Dry Clean",
                    Gender = "Unisex",
                    AvailableSizes = new[] { "S", "M", "L", "XL" },
                    Colors = new[] { "Oatmeal Beige", "Charcoal" }
                }),
                variantPrice: 2799m,
                variantSalePrice: 1999m,
                variantCostPrice: 950m,
                variantInventory: 32,
                imageUrls: new[] { "https://images.unsplash.com/photo-1620799140408-edc6dcb6d633?auto=format&fit=crop&w=800&q=80" },
                subcategoryId: subJacket?.CategoryId,
                gender: "Unisex");
        }
    }
}
