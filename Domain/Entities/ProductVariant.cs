using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Domain.Entities
{
    public class ProductVariant
    {
        public int ProductVariantId { get; set; }
        public int ProductId { get; set; }
        public int ColorId { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal SalePrice { get; set; }
        public int Discount { get; set; }
        public int Inventory { get; set; }
        public List<string> Image { get; set; } = new();

        public virtual Color Color { get; set; } = null!;
        [JsonIgnore]
        public virtual Product Product { get; set; } = null!;

        public virtual ICollection<ProductVariantSize> ProductVariantSizes { get; set; } = new List<ProductVariantSize>();
    }
}
