using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public class ApproveStoreRequestCommandHandler(
        IApplicationDbcontext context,
        UserManager<Domain.Entities.Customer>? userManager = null)
        : IRequestHandler<ApproveStoreRequestCommand, GenericResponse<StoreRequestDto>>
    {
        public async Task<GenericResponse<StoreRequestDto>> Handle(ApproveStoreRequestCommand command, CancellationToken cancellationToken)
        {
            var id = command.Id;
            var reviewDto = command.ReviewDto;
            var reviewerId = command.ReviewerId;

            var storeRequest = await context.StoreRequests
                .Include(r => r.CreatedTenant)
                .Include(r => r.AssignedAdminUser)
                .FirstOrDefaultAsync(r => r.StoreRequestId == id, cancellationToken);

            if (storeRequest == null)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Store request #{id} not found."
                };
            }

            if (storeRequest.Status == StoreRequestStatus.Approved && storeRequest.CreatedTenantId.HasValue)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Store request #{id} has already been approved."
                };
            }

            var rawSlug = !string.IsNullOrWhiteSpace(storeRequest.DesiredSlug)
                ? storeRequest.DesiredSlug
                : "store-" + storeRequest.StoreRequestId;
            var slug = rawSlug.Trim().ToLowerInvariant();
            var slugExists = await context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == slug && t.TenantId != (storeRequest.CreatedTenantId ?? 0), cancellationToken);

            if (slugExists)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Tenant slug '{slug}' is already taken by another store."
                };
            }

            // Determine admin assignment if supplied in reviewDto
            Domain.Entities.Customer? adminUser = null;
            if (reviewDto?.CreateNewAdmin == true && !string.IsNullOrWhiteSpace(reviewDto.AdminEmail))
            {
                var email = reviewDto.AdminEmail.Trim().ToLowerInvariant();
                adminUser = await context.Customer.FirstOrDefaultAsync(c => c.Email == email, cancellationToken);
                if (adminUser == null && userManager != null)
                {
                    var newCustomer = new Domain.Entities.Customer
                    {
                        UserName = email,
                        Email = email,
                        FirstName = !string.IsNullOrWhiteSpace(reviewDto.AdminFirstName) ? reviewDto.AdminFirstName.Trim() : (storeRequest.OwnerFirstName ?? "Store"),
                        LastName = !string.IsNullOrWhiteSpace(reviewDto.AdminLastName) ? reviewDto.AdminLastName.Trim() : (storeRequest.OwnerLastName ?? "Admin"),
                        Address = !string.IsNullOrWhiteSpace(storeRequest.BusinessAddress) ? storeRequest.BusinessAddress : "Store HQ",
                        EmailConfirmed = true
                    };
                    var pw = !string.IsNullOrWhiteSpace(reviewDto.AdminPassword) ? reviewDto.AdminPassword : "StoreAdmin@123!";
                    var createRes = await userManager.CreateAsync(newCustomer, pw);
                    if (!createRes.Succeeded)
                    {
                        var errors = string.Join("; ", createRes.Errors.Select(e => e.Description));
                        return new GenericResponse<StoreRequestDto>
                        {
                            Success = false,
                            Message = $"Failed to create admin user: {errors}"
                        };
                    }
                    try { await userManager.AddToRoleAsync(newCustomer, "Administrator"); } catch { }
                    try { await userManager.AddToRoleAsync(newCustomer, "StoreAdmin"); } catch { }
                    adminUser = newCustomer;
                }
            }
            else if (reviewDto?.AssignAdminUserId.GetValueOrDefault() > 0)
            {
                adminUser = await context.Customer.FirstOrDefaultAsync(c => c.Id == reviewDto.AssignAdminUserId!.Value, cancellationToken);
            }
            else if (storeRequest.RequesterUserId.GetValueOrDefault() > 0)
            {
                adminUser = await context.Customer.FirstOrDefaultAsync(c => c.Id == storeRequest.RequesterUserId!.Value, cancellationToken);
            }

            var hasAssignedAdmin = adminUser != null;

            Tenant? tenant = null;
            if (storeRequest.CreatedTenantId.HasValue)
            {
                tenant = await context.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .FirstOrDefaultAsync(t => t.TenantId == storeRequest.CreatedTenantId.Value, cancellationToken);
            }

            if (tenant == null)
            {
                tenant = new Tenant
                {
                    Slug = slug,
                    StoreName = !string.IsNullOrWhiteSpace(storeRequest.StoreName)
                        ? storeRequest.StoreName
                        : (!string.IsNullOrWhiteSpace(storeRequest.BusinessName) ? storeRequest.BusinessName : "Storefront"),
                    CustomDomain = storeRequest.CustomDomain,
                    OwnerCustomerId = adminUser?.Id,
                    Status = hasAssignedAdmin ? TenantStatus.Active : TenantStatus.SetupPending,
                    CreatedAt = DateTime.UtcNow,
                    ActivatedAt = hasAssignedAdmin ? DateTime.UtcNow : null,
                    SourceApplicationId = storeRequest.StoreRequestId
                };

                await context.Tenants.AddAsync(tenant, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);

                var settings = new TenantSettings
                {
                    TenantId = tenant.TenantId,
                    PrimaryColor = "#111827",
                    AccentColor = "#1d4ed8",
                    BackgroundColor = "#f8f9fb",
                    Currency = "INR",
                    FreeShippingThreshold = 500m,
                    DefaultShippingFee = 50m,
                    TaxPercentage = 18m,
                    SupportEmail = storeRequest.ContactEmail,
                    SupportPhone = storeRequest.ContactPhone
                };

                await context.TenantSettings.AddAsync(settings, cancellationToken);
                tenant.Settings = settings;
            }
            else
            {
                if (hasAssignedAdmin)
                {
                    tenant.Status = TenantStatus.Active;
                    tenant.ActivatedAt ??= DateTime.UtcNow;
                    tenant.OwnerCustomerId = adminUser?.Id;
                }
            }

            // Update store request status
            storeRequest.Status = StoreRequestStatus.Approved;
            storeRequest.AdminNotes = reviewDto?.AdminNotes ?? reviewDto?.Notes ?? "Approved by Super Administrator.";
            storeRequest.CreatedTenantId = tenant.TenantId;
            storeRequest.ReviewedAt = DateTime.UtcNow;
            storeRequest.ReviewedByUserId = reviewerId;

            if (adminUser != null)
            {
                storeRequest.AssignedAdminUserId = adminUser.Id;
                storeRequest.AssignedAdminUser = adminUser;

                var existingMembership = await context.TenantUserMemberships
                    .FirstOrDefaultAsync(m => m.TenantId == tenant.TenantId && m.UserId == adminUser.Id && m.Role == "StoreAdmin", cancellationToken);

                if (existingMembership == null)
                {
                    var membership = new TenantUserMembership
                    {
                        TenantId = tenant.TenantId,
                        UserId = adminUser.Id,
                        Role = "StoreAdmin",
                        Status = MembershipStatus.Active,
                        AssignedAt = DateTime.UtcNow,
                        AssignedByUserId = reviewerId
                    };
                    await context.TenantUserMemberships.AddAsync(membership, cancellationToken);
                }
                else
                {
                    existingMembership.Status = MembershipStatus.Active;
                    existingMembership.RevokedAt = null;
                }
            }

            var auditLog = new TenantAuditLog
            {
                TenantId = tenant.TenantId,
                ActorUserId = reviewerId,
                Action = "STORE_APPROVED",
                Details = $"Store '{tenant.StoreName}' (Slug: {tenant.Slug}) approved by Super Admin. Status: {tenant.Status}. Assigned Admin: {adminUser?.Email ?? "None"}.",
                IpAddress = command.RemoteIpAddress,
                CreatedAt = DateTime.UtcNow
            };
            await context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            storeRequest.CreatedTenant = tenant;

            return new GenericResponse<StoreRequestDto>
            {
                Success = true,
                Message = "Store request approved successfully.",
                Content = TenantMapper.MapToStoreRequestDto(storeRequest)
            };
        }
    }
}
