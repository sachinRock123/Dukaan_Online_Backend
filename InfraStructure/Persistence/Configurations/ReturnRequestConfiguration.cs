using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfraStructure.Persistence.Configurations
{
    public class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequest>
    {
        public void Configure(EntityTypeBuilder<ReturnRequest> builder)
        {
            builder.HasKey(r => r.ReturnRequestId);

            builder.Property(r => r.RefundAmount)
                .HasColumnType("decimal(18,2)");

            builder.HasMany(r => r.ReturnItems)
                .WithOne(ri => ri.ReturnRequest)
                .HasForeignKey(ri => ri.ReturnRequestId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class ReturnRequestItemConfiguration : IEntityTypeConfiguration<ReturnRequestItem>
    {
        public void Configure(EntityTypeBuilder<ReturnRequestItem> builder)
        {
            builder.HasKey(ri => ri.ReturnRequestItemId);

            builder.Property(ri => ri.UnitPrice)
                .HasColumnType("decimal(18,2)");
        }
    }
}
