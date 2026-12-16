using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InfraStructure.Context
{
    public class ApplicationDbContext : IdentityDbContext<Customer, Role, int>, IApplicationDbcontext
    {
        private readonly ITenantContext? _tenantContext;

        public int CurrentTenantId => _tenantContext?.CurrentTenantId ?? 1;
        public bool IsSuperAdmin => _tenantContext?.IsSuperAdminRequest ?? false;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ITenantContext? tenantContext = null) : base(options)
        {
            _tenantContext = tenantContext;
        }

        public DbSet<Tenant> Tenants { get; set; }
        public DbSet<TenantSettings> TenantSettings { get; set; }
        public DbSet<StoreRequest> StoreRequests { get; set; }
        public DbSet<TenantUserMembership> TenantUserMemberships { get; set; }
        public DbSet<TenantAuditLog> TenantAuditLogs { get; set; }

        public DbSet<Product> Product { get; set; }
        public DbSet<ProductVariant> ProductVariants { get; set; }
        public DbSet<ProductVariantSize> ProductVariantSizes { get; set; }
        public DbSet<Customer> Customer { get; set; }
        public DbSet<CustomerAddress> CustomerAddresses { get; set; }
        public DbSet<Category> Category { get; set; }
        public DbSet<Brand> Brand { get; set; }
        public DbSet<Order> Order { get; set; }
        public DbSet<OrderItem> OrderItem { get; set; }
        public DbSet<Cart> Cart { get; set; }
        public DbSet<Wishlist> Wishlist { get; set; }
        public DbSet<Review> Review { get; set; }
        public DbSet<Coupon> Coupons { get; set; }
        public DbSet<ReturnRequest> ReturnRequests { get; set; }
        public DbSet<ReturnRequestItem> ReturnRequestItems { get; set; }
        public DbSet<Size> Sizes { get; set; }
        public DbSet<Fit> Fits { get; set; }
        public DbSet<Sleeve> Sleeves { get; set; }
        public DbSet<NeckType> NeckTypes { get; set; }
        public DbSet<FabricCare> FabricCares { get; set; }
        public DbSet<Fabric> Fabrics { get; set; }
        public DbSet<Color> Colors { get; set; }
        public DbSet<EmailOtp> EmailOtps { get; set; }
        public DbSet<InventoryTransaction> InventoryTransactions { get; set; }
        public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
        public DbSet<TenantSubscription> TenantSubscriptions { get; set; }
        public DbSet<PlatformInvoice> PlatformInvoices { get; set; }
        public DbSet<PlatformInvoiceItem> PlatformInvoiceItems { get; set; }
        public DbSet<DemoBooking> DemoBookings { get; set; }
        public DbSet<FashionCategory> FashionCategories { get; set; }
        public DbSet<StoreCategory> StoreCategories { get; set; }

        public override int SaveChanges()
        {
            ApplyTenantRules();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyTenantRules();
            return await base.SaveChangesAsync(cancellationToken);
        }

        public async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            return await Database.BeginTransactionAsync(cancellationToken);
        }

        private void ApplyTenantRules()
        {
            var currentTenantId = CurrentTenantId;

            foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity.TenantId == 0)
                    {
                        entry.Entity.TenantId = currentTenantId;
                    }
                }
                else if (entry.State == EntityState.Modified)
                {
                    if (entry.Entity.TenantId == 0)
                    {
                        if (currentTenantId > 0)
                        {
                            entry.Entity.TenantId = currentTenantId;
                        }
                        else
                        {
                            entry.Property(nameof(ITenantEntity.TenantId)).IsModified = false;
                        }
                    }
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Automatically apply all IEntityTypeConfiguration<T> classes in assembly
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

            // Global Multi-Tenancy Query Filters
            ConfigureMultiTenancyFilters(modelBuilder);

            // Seed Initial Static Data & Default Tenant
            SeedInitialData(modelBuilder);
        }

        private void ConfigureMultiTenancyFilters(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<ProductVariant>()
                .HasQueryFilter(e => IsSuperAdmin || e.Product.TenantId == CurrentTenantId);

            modelBuilder.Entity<Category>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<Brand>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<Order>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<OrderItem>()
                .HasQueryFilter(e => IsSuperAdmin || e.Order.TenantId == CurrentTenantId);

            modelBuilder.Entity<Cart>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<CustomerAddress>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<Wishlist>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<Review>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<Coupon>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<ReturnRequest>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<DemoBooking>().HasKey(d => d.BookingId);
            modelBuilder.Entity<PlatformInvoice>().HasKey(p => p.InvoiceId);
            modelBuilder.Entity<PlatformInvoiceItem>().HasKey(p => p.InvoiceItemId);
            modelBuilder.Entity<SubscriptionPlan>().HasKey(s => s.PlanId);
            modelBuilder.Entity<TenantSubscription>().HasKey(t => t.SubscriptionId);
            modelBuilder.Entity<InventoryTransaction>().HasKey(i => i.TransactionId);

            modelBuilder.Entity<InventoryTransaction>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<PlatformInvoice>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<TenantSubscription>()
                .HasQueryFilter(e => IsSuperAdmin || e.TenantId == CurrentTenantId);

            modelBuilder.Entity<FashionCategory>()
                .HasKey(c => c.CategoryId);

            modelBuilder.Entity<FashionCategory>()
                .HasOne(c => c.ParentCategory)
                .WithMany(p => p.Subcategories)
                .HasForeignKey(c => c.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StoreCategory>()
                .HasKey(sc => sc.StoreCategoryId);

            modelBuilder.Entity<StoreCategory>()
                .HasOne(sc => sc.Tenant)
                .WithMany()
                .HasForeignKey(sc => sc.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<StoreCategory>()
                .HasOne(sc => sc.Category)
                .WithMany(c => c.StoreCategories)
                .HasForeignKey(sc => sc.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        private static void SeedInitialData(ModelBuilder modelBuilder)
        {
            // Seed Initial Default Tenant
            modelBuilder.Entity<Tenant>().HasData(new Tenant
            {
                TenantId = 1,
                Slug = "default",
                StoreName = "DukaanOnline",
                IndustryType = IndustryType.ClothingFashion,
                Status = TenantStatus.Active,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });

            modelBuilder.Entity<TenantSettings>().HasData(new TenantSettings
            {
                TenantSettingsId = 1,
                TenantId = 1,
                PrimaryColor = "#111827",
                AccentColor = "#1d4ed8",
                BackgroundColor = "#f8f9fb",
                Currency = "INR",
                FreeShippingThreshold = 500m,
                DefaultShippingFee = 50m,
                TaxPercentage = 18m
            });

            modelBuilder.Entity<Sleeve>().HasData(SeedData.GetSleeves());
            modelBuilder.Entity<Fit>().HasData(SeedData.GetFits());
            modelBuilder.Entity<Size>().HasData(SeedData.GetSizes());
            modelBuilder.Entity<NeckType>().HasData(SeedData.GetNeckTypes());
            modelBuilder.Entity<FabricCare>().HasData(SeedData.GetFabricCares());
            modelBuilder.Entity<Category>().HasData(SeedData.GetCategories());
            modelBuilder.Entity<Fabric>().HasData(SeedData.GetFabrics());
            modelBuilder.Entity<Color>().HasData(SeedData.GetColors());
        }
    }
}
