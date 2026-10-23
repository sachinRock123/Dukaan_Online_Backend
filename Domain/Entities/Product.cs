using Domain.Common;
using System;
using System.Collections.Generic;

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
        public int BrandId { get; set; }
        public DateTime ListedOn { get; set; }
        public string ListedBy { get; set; } = string.Empty;
        public int FitId { get; set; }
        public int FabricId { get; set; }
        public int SleeveId { get; set; }
        public bool Reversible { get; set; }
        public int NeckTypeId { get; set; }
        public int FabricCareId { get; set; }

        public virtual Category Category { get; set; } = null!;
        public virtual Brand Brand { get; set; } = null!;
        public virtual Fit Fit { get; set; } = null!;
        public virtual Sleeve Sleeve { get; set; } = null!;
        public virtual NeckType NeckType { get; set; } = null!;
        public virtual FabricCare FabricCare { get; set; } = null!;
        public virtual Fabric Fabric { get; set; } = null!;
        public virtual ICollection<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();
    }
}
