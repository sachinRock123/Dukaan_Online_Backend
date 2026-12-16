using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfraStructure.Persistence.Configurations
{
    public class InventoryTransactionConfiguration : IEntityTypeConfiguration<InventoryTransaction>
    {
        public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
        {
            builder.HasKey(t => t.TransactionId);

            builder.HasIndex(t => new { t.TenantId, t.ProductVariantId });
            builder.HasIndex(t => new { t.TenantId, t.CreatedAt });

            builder.HasOne(t => t.ProductVariant)
                .WithMany()
                .HasForeignKey(t => t.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.Tenant)
                .WithMany()
                .HasForeignKey(t => t.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
    {
        public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
        {
            builder.HasKey(p => p.PlanId);

            builder.HasData(
                new SubscriptionPlan
                {
                    PlanId = 1,
                    PlanName = "Starter",
                    Description = "Ideal for new neighborhood shops digitising their catalog.",
                    MonthlyPrice = 999.00m,
                    AnnualPrice = 9999.00m,
                    MaxProducts = 250,
                    AllowCustomDomain = false,
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    PlanId = 2,
                    PlanName = "Growth",
                    Description = "Ideal for established retailers requiring custom domains and inventory alerts.",
                    MonthlyPrice = 2499.00m,
                    AnnualPrice = 24999.00m,
                    MaxProducts = 2500,
                    AllowCustomDomain = true,
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    PlanId = 3,
                    PlanName = "Enterprise Scale",
                    Description = "Unlimited catalog scale with dedicated account manager and multi-staff access.",
                    MonthlyPrice = 5999.00m,
                    AnnualPrice = 59999.00m,
                    MaxProducts = -1,
                    AllowCustomDomain = true,
                    IsActive = true
                }
            );
        }
    }

    public class TenantSubscriptionConfiguration : IEntityTypeConfiguration<TenantSubscription>
    {
        public void Configure(EntityTypeBuilder<TenantSubscription> builder)
        {
            builder.HasKey(s => s.SubscriptionId);

            builder.HasOne(s => s.Tenant)
                .WithMany()
                .HasForeignKey(s => s.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(s => s.Plan)
                .WithMany()
                .HasForeignKey(s => s.PlanId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PlatformInvoiceConfiguration : IEntityTypeConfiguration<PlatformInvoice>
    {
        public void Configure(EntityTypeBuilder<PlatformInvoice> builder)
        {
            builder.HasKey(i => i.InvoiceId);

            builder.HasIndex(i => i.InvoiceNumber).IsUnique();
            builder.HasIndex(i => new { i.TenantId, i.Status, i.DueDate });

            builder.HasOne(i => i.Tenant)
                .WithMany()
                .HasForeignKey(i => i.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(i => i.Items)
                .WithOne(item => item.Invoice)
                .HasForeignKey(item => item.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class DemoBookingConfiguration : IEntityTypeConfiguration<DemoBooking>
    {
        public void Configure(EntityTypeBuilder<DemoBooking> builder)
        {
            builder.HasKey(b => b.BookingId);

            builder.HasIndex(b => new { b.ScheduledDate, b.Status });

            builder.HasOne(b => b.StoreRequest)
                .WithMany()
                .HasForeignKey(b => b.StoreRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(b => b.ConsultantUser)
                .WithMany()
                .HasForeignKey(b => b.ConsultantUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
