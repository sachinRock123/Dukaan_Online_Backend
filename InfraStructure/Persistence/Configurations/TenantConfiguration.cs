using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfraStructure.Persistence.Configurations
{
    public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
    {
        public void Configure(EntityTypeBuilder<Tenant> builder)
        {
            builder.HasKey(t => t.TenantId);

            builder.HasIndex(t => t.Slug)
                .IsUnique();

            builder.HasIndex(t => t.CustomDomain);

            builder.HasOne(t => t.SourceApplication)
                .WithMany()
                .HasForeignKey(t => t.SourceApplicationId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }

    public class TenantSettingsConfiguration : IEntityTypeConfiguration<TenantSettings>
    {
        public void Configure(EntityTypeBuilder<TenantSettings> builder)
        {
            builder.HasKey(ts => ts.TenantSettingsId);

            builder.HasOne(ts => ts.Tenant)
                .WithOne(t => t.Settings)
                .HasForeignKey<TenantSettings>(ts => ts.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Property(ts => ts.DefaultShippingFee)
                .HasColumnType("decimal(18,2)");

            builder.Property(ts => ts.FreeShippingThreshold)
                .HasColumnType("decimal(18,2)");

            builder.Property(ts => ts.TaxPercentage)
                .HasColumnType("decimal(5,2)");
        }
    }

    public class StoreRequestConfiguration : IEntityTypeConfiguration<StoreRequest>
    {
        public void Configure(EntityTypeBuilder<StoreRequest> builder)
        {
            builder.HasKey(sr => sr.StoreRequestId);

            builder.HasIndex(sr => sr.ReferenceNumber)
                .IsUnique();

            builder.HasIndex(sr => sr.DesiredSlug);

            builder.HasOne(sr => sr.RequesterUser)
                .WithMany()
                .HasForeignKey(sr => sr.RequesterUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(sr => sr.AssignedAdminUser)
                .WithMany()
                .HasForeignKey(sr => sr.AssignedAdminUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(sr => sr.CreatedTenant)
                .WithMany()
                .HasForeignKey(sr => sr.CreatedTenantId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }

    public class TenantUserMembershipConfiguration : IEntityTypeConfiguration<TenantUserMembership>
    {
        public void Configure(EntityTypeBuilder<TenantUserMembership> builder)
        {
            builder.HasKey(m => m.TenantUserMembershipId);

            builder.HasIndex(m => new { m.TenantId, m.UserId, m.Role })
                .IsUnique();

            builder.HasOne(m => m.Tenant)
                .WithMany(t => t.Memberships)
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(m => m.User)
                .WithMany(u => u.TenantMemberships)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(m => m.AssignedByUser)
                .WithMany()
                .HasForeignKey(m => m.AssignedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class TenantAuditLogConfiguration : IEntityTypeConfiguration<TenantAuditLog>
    {
        public void Configure(EntityTypeBuilder<TenantAuditLog> builder)
        {
            builder.HasKey(a => a.AuditLogId);

            builder.HasOne(a => a.Tenant)
                .WithMany(t => t.AuditLogs)
                .HasForeignKey(a => a.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(a => a.ActorUser)
                .WithMany()
                .HasForeignKey(a => a.ActorUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
