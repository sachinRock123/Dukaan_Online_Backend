using Domain.Common;

namespace Domain.Entities
{
    public class Wishlist : ITenantEntity
    {
        public int WishlistId { get; set; }
        public int TenantId { get; set; }
        public int CustomerId { get; set; }
        public int ProductId { get; set; }

        public virtual Customer Customer { get; set; } = null!;
        public virtual Product Product { get; set; } = null!;
    }
}
