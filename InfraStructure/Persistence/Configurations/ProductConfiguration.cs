using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfraStructure.Persistence.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.HasKey(p => p.ProductId);
        }
    }

    public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
    {
        public void Configure(EntityTypeBuilder<ProductVariant> builder)
        {
            builder.HasKey(pv => pv.ProductVariantId);
        }
    }

    public class ProductVariantSizeConfiguration : IEntityTypeConfiguration<ProductVariantSize>
    {
        public void Configure(EntityTypeBuilder<ProductVariantSize> builder)
        {
            builder.HasKey(pvs => new { pvs.ProductVariantId, pvs.SizeId });

            builder.HasOne(pvs => pvs.ProductVariant)
                .WithMany(pv => pv.ProductVariantSizes)
                .HasForeignKey(pvs => pvs.ProductVariantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(pvs => pvs.Size)
                .WithMany()
                .HasForeignKey(pvs => pvs.SizeId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class FabricConfiguration : IEntityTypeConfiguration<Fabric>
    {
        public void Configure(EntityTypeBuilder<Fabric> builder)
        {
            builder.HasKey(f => f.FabricId);
        }
    }
}
