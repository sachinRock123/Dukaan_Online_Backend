using System.Collections.Generic;

namespace Domain.Entities
{
    public class Fabric
    {
        public int FabricId { get; set; }
        public string FabricName { get; set; } = string.Empty;
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class FabricCare
    {
        public int FabricCareId { get; set; }
        public string CareInstructions { get; set; } = string.Empty;
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class NeckType
    {
        public int NeckTypeId { get; set; }
        public string NeckTypeName { get; set; } = string.Empty;
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class Sleeve
    {
        public int SleeveId { get; set; }
        public string SleeveType { get; set; } = string.Empty;
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class Fit
    {
        public int FitId { get; set; }
        public string FitName { get; set; } = string.Empty;
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class Size
    {
        public int SizeId { get; set; }
        public string SizeName { get; set; } = string.Empty;
    }
}
