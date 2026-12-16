using Domain.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    public class Product : ITenantEntity
    {
        public int ProductId { get; set; }
        public int TenantId { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int? SubcategoryId { get; set; }
        public string? Gender { get; set; }
        public int? BrandId { get; set; }
        public IndustryType IndustryType { get; set; } = IndustryType.ClothingFashion;
        [Column(TypeName = "decimal(18,2)")]
        public decimal BasePrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal CostPrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxPercentage { get; set; } = 18m;
        public bool IsActive { get; set; } = true;
        public string? IndustryAttributesJson { get; set; }
        public DateTime ListedOn { get; set; } = DateTime.UtcNow;
        public string ListedBy { get; set; } = "Seller";

        // Apparel-specific attributes (Nullable for non-apparel industries)
        public int? FitId { get; set; }
        public int? FabricId { get; set; }
        public int? SleeveId { get; set; }
        public bool Reversible { get; set; }
        public int? NeckTypeId { get; set; }
        public int? FabricCareId { get; set; }

        public virtual Category Category { get; set; } = null!;
        public virtual Brand? Brand { get; set; }
        public virtual Fit? Fit { get; set; }
        public virtual Sleeve? Sleeve { get; set; }
        public virtual NeckType? NeckType { get; set; }
        public virtual FabricCare? FabricCare { get; set; }
        public virtual Fabric? Fabric { get; set; }
        public virtual ICollection<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();
    }
}
