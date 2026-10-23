using Domain.Common;
using System.Collections.Generic;

namespace Domain.Entities
{
    public class Category : ITenantEntity
    {
        public int CategoryId { get; set; }
        public int TenantId { get; set; }
        public string Name { get; set; } = string.Empty;

        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
