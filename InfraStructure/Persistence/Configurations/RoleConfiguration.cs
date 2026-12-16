using InfraStructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;

namespace InfraStructure.Persistence.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            var staticDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            builder.HasData(
                new Role { Id = 1, Name = "SuperAdministrator", NormalizedName = "SUPERADMINISTRATOR", CreatedAt = staticDate },
                new Role { Id = 2, Name = "Administrator", NormalizedName = "ADMINISTRATOR", CreatedAt = staticDate },
                new Role { Id = 3, Name = "Seller", NormalizedName = "SELLER", CreatedAt = staticDate },
                new Role { Id = 4, Name = "Visitor", NormalizedName = "VISITOR", CreatedAt = staticDate },
                new Role { Id = 5, Name = "StoreAdmin", NormalizedName = "STOREADMIN", CreatedAt = staticDate }
            );
        }
    }
}
