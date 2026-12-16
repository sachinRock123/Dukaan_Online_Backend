using System;

namespace Domain.Entities
{
    public class StoreCategory
    {
        public int StoreCategoryId { get; set; }
        public int TenantId { get; set; }
        public int CategoryId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual Tenant Tenant { get; set; } = null!;
        public virtual FashionCategory Category { get; set; } = null!;
    }
}
