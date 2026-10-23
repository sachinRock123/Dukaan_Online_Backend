using System.Collections.Generic;

namespace Domain.Entities
{
    public class Color
    {
        public int ColorId { get; set; }
        public string ColorName { get; set; } = string.Empty;
        public virtual ICollection<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();
    }
}
