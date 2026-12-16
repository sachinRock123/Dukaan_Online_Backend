using Domain.Common;
using System;

namespace Domain.Entities
{
    public class Review : ITenantEntity
    {
        public int ReviewId { get; set; }
        public int TenantId { get; set; }
        public int CustomerId { get; set; }
        public int ProductId { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime ReviewDate { get; set; }

        public virtual Customer Customer { get; set; } = null!;
        public virtual Product Product { get; set; } = null!;
    }
}
