using Domain.Common;
using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;

namespace Domain.Entities
{
    public class Customer : IdentityUser<int>
    {
        public required string FirstName { get; set; }
        public string? LastName { get; set; }
        public required string Address { get; set; }
        public virtual ICollection<CustomerAddress> CustomerAddresses { get; set; } = new List<CustomerAddress>();
        public virtual ICollection<TenantUserMembership> TenantMemberships { get; set; } = new List<TenantUserMembership>();
    }
}
