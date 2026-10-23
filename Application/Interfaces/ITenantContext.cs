using Domain.Entities;

namespace Application.Interfaces
{
    public interface ITenantContext
    {
        int? CurrentTenantId { get; }
        string? CurrentTenantSlug { get; }
        Tenant? CurrentTenant { get; }
        bool IsSuperAdminRequest { get; }

        void SetTenant(Tenant tenant);
        void SetSuperAdminMode(bool isSuperAdmin);
    }
}
