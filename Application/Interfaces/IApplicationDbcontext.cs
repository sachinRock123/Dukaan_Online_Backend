using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IApplicationDbcontext 
    {
        DbSet<Product> Product { get; set; }
        DbSet<Customer> Customer { get; set; }
        DbSet<CustomerAddress> CustomerAddresses { get; set; }
        DbSet<Category> Category { get; set; }
        DbSet<Brand> Brand { get; set; }
        DbSet<Order> Order { get; set; }
        DbSet<OrderItem> OrderItem { get; set; }
        DbSet<Cart> Cart { get; set; }
        DbSet<Wishlist> Wishlist { get; set; }
        DbSet<Review> Review { get; set; }
        DbSet<Coupon> Coupons { get; set; }
        DbSet<ReturnRequest> ReturnRequests { get; set; }
        DbSet<ReturnRequestItem> ReturnRequestItems { get; set; }
        DbSet<ProductVariant> ProductVariants { get; set; }
        DbSet<ProductVariantSize> ProductVariantSizes { get; set; }
        DbSet<Tenant> Tenants { get; set; }
        DbSet<TenantSettings> TenantSettings { get; set; }
        DbSet<StoreRequest> StoreRequests { get; set; }
        DbSet<TenantUserMembership> TenantUserMemberships { get; set; }
        DbSet<TenantAuditLog> TenantAuditLogs { get; set; }
        DbSet<Size> Sizes { get; set; }
        DbSet<InventoryTransaction> InventoryTransactions { get; set; }
        DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
        DbSet<TenantSubscription> TenantSubscriptions { get; set; }
        DbSet<PlatformInvoice> PlatformInvoices { get; set; }
        DbSet<PlatformInvoiceItem> PlatformInvoiceItems { get; set; }
        DbSet<DemoBooking> DemoBookings { get; set; }
        DbSet<FashionCategory> FashionCategories { get; set; }
        DbSet<StoreCategory> StoreCategories { get; set; }
        int CurrentTenantId { get; }
        Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade Database { get; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    }
}
