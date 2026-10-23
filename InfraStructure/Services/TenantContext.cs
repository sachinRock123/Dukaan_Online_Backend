using Application.Interfaces;
using Domain.Entities;

namespace InfraStructure.Services
{
    public class TenantContext : ITenantContext
    {
        public int? CurrentTenantId => CurrentTenant?.TenantId;
        public string? CurrentTenantSlug => CurrentTenant?.Slug;
        public Tenant? CurrentTenant { get; private set; }
        public bool IsSuperAdminRequest { get; private set; }

        public void SetTenant(Tenant tenant)
        {
            CurrentTenant = tenant;
        }

        public void SetSuperAdminMode(bool isSuperAdmin)
        {
            IsSuperAdminRequest = isSuperAdmin;
        }
    }
}
