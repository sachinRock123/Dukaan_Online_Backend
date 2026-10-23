using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfraStructure.Persistence.Configurations
{
    public class CouponConfiguration : IEntityTypeConfiguration<Coupon>
    {
        public void Configure(EntityTypeBuilder<Coupon> builder)
        {
            builder.HasKey(c => c.CouponId);

            builder.Property(c => c.DiscountValue)
                .HasColumnType("decimal(18,2)");

            builder.Property(c => c.MinOrderAmount)
                .HasColumnType("decimal(18,2)");

            builder.Property(c => c.MaxDiscountAmount)
                .HasColumnType("decimal(18,2)");
        }
    }
}
