using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        public DbSet<Size> Sizes { get; set; }
        public DbSet<Fit> Fits { get; set; }
        public DbSet<Sleeve> Sleeves { get; set; }
        public DbSet<NeckType> NeckTypes { get; set; }
        public DbSet<FabricCare> FabricCares { get; set; }
        public DbSet<EmailOtp> EmailOtps { get; set; }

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

        private void ApplyTenantRules()
        {
            var currentTenantId = CurrentTenantId;

            foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity.TenantId == 0 || (entry.Entity.TenantId == 1 && currentTenantId != 1))
                    {
                        entry.Entity.TenantId = currentTenantId;
                    }
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Tenant configuration
            modelBuilder.Entity<Tenant>()
                .HasKey(t => t.TenantId);

            modelBuilder.Entity<Tenant>()
                .HasIndex(t => t.Slug)
                .IsUnique();

            modelBuilder.Entity<Tenant>()
                .HasIndex(t => t.CustomDomain);

            modelBuilder.Entity<TenantSettings>()
                .HasKey(ts => ts.TenantSettingsId);

            modelBuilder.Entity<TenantSettings>()
                .HasOne(ts => ts.Tenant)
                .WithOne(t => t.Settings)
                .HasForeignKey<TenantSettings>(ts => ts.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TenantSettings>()
                .Property(ts => ts.DefaultShippingFee)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<TenantSettings>()
                .Property(ts => ts.FreeShippingThreshold)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<TenantSettings>()
                .Property(ts => ts.TaxPercentage)
                .HasColumnType("decimal(5,2)");

            modelBuilder.Entity<StoreRequest>()
                .HasKey(sr => sr.StoreRequestId);

            modelBuilder.Entity<Product>()
                .HasKey(p => p.ProductId);

            modelBuilder.Entity<ProductVariant>()
                .HasKey(pv => pv.ProductVariantId);

            modelBuilder.Entity<Fabric>()
                .HasKey(f => f.FabricId);

            modelBuilder.Entity<ProductVariantSize>()
                .HasKey(pvs => new { pvs.ProductVariantId, pvs.SizeId });

            modelBuilder.Entity<ProductVariantSize>()
                .HasOne(pvs => pvs.ProductVariant)
                .WithMany(pv => pv.ProductVariantSizes)
                .HasForeignKey(pvs => pvs.ProductVariantId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CustomerAddress>()
                .HasKey(address => address.CustomerAddressId);

            modelBuilder.Entity<CustomerAddress>()
                .HasOne(address => address.Customer)
                .WithMany(customer => customer.CustomerAddresses)
                .HasForeignKey(address => address.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CustomerAddress>()
                .HasIndex(address => new { address.CustomerId, address.IsDefault });

            // Global Multi-Tenancy Query Filters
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

            // Seed Roles
            modelBuilder.ApplyConfiguration(new RoleConfiguration());

            // Seed Initial Default Tenant
            modelBuilder.Entity<Tenant>().HasData(new Tenant
            {
                TenantId = 1,
                Slug = "default",
                StoreName = "Style Thread",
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
