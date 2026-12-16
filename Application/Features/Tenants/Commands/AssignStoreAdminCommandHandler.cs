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
    public class AssignStoreAdminCommandHandler(
        IApplicationDbcontext context,
        UserManager<Domain.Entities.Customer>? userManager = null)
        : IRequestHandler<AssignStoreAdminCommand, GenericResponse<StoreRequestDto>>
    {
        public async Task<GenericResponse<StoreRequestDto>> Handle(AssignStoreAdminCommand command, CancellationToken cancellationToken)
        {
            var id = command.Id;
            var request = command.Request;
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
                    Message = $"Store application #{id} not found."
                };
            }

            if (!storeRequest.CreatedTenantId.HasValue)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = "Store application has not yet been approved or provisioned."
                };
            }

            var tenant = await context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == storeRequest.CreatedTenantId.Value, cancellationToken);

            if (tenant == null)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Tenant #{storeRequest.CreatedTenantId} not found."
                };
            }

            Domain.Entities.Customer? targetUser = null;

            if (request.CreateNew && !string.IsNullOrWhiteSpace(request.Email))
            {
                var email = request.Email.Trim().ToLowerInvariant();
                targetUser = await context.Customer.FirstOrDefaultAsync(c => c.Email == email, cancellationToken);
                if (targetUser == null && userManager != null)
                {
                    targetUser = new Domain.Entities.Customer
                    {
                        UserName = email,
                        Email = email,
                        FirstName = !string.IsNullOrWhiteSpace(request.FirstName) ? request.FirstName.Trim() : storeRequest.OwnerFirstName,
                        LastName = !string.IsNullOrWhiteSpace(request.LastName) ? request.LastName.Trim() : storeRequest.OwnerLastName,
                        Address = !string.IsNullOrWhiteSpace(storeRequest.BusinessAddress) ? storeRequest.BusinessAddress : "Store HQ",
                        EmailConfirmed = true
                    };
                    var pw = !string.IsNullOrWhiteSpace(request.Password) ? request.Password : "StoreAdmin@123!";
                    var result = await userManager.CreateAsync(targetUser, pw);
                    if (!result.Succeeded)
                    {
                        var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                        return new GenericResponse<StoreRequestDto>
                        {
                            Success = false,
                            Message = $"Could not create StoreAdmin account: {errors}"
                        };
                    }
                    try { await userManager.AddToRoleAsync(targetUser, "Administrator"); } catch { }
                    try { await userManager.AddToRoleAsync(targetUser, "StoreAdmin"); } catch { }
                }
            }
            else if (request.UserId.HasValue && request.UserId.Value > 0)
            {
                targetUser = await context.Customer.FirstOrDefaultAsync(c => c.Id == request.UserId.Value, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(request.Email))
            {
                targetUser = await context.Customer.FirstOrDefaultAsync(c => c.Email == request.Email.Trim().ToLowerInvariant(), cancellationToken);
            }

            if (targetUser == null)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = "Valid target administrator user must be provided."
                };
            }

            var membership = await context.TenantUserMemberships
                .FirstOrDefaultAsync(m => m.TenantId == tenant.TenantId && m.UserId == targetUser.Id && m.Role == "StoreAdmin", cancellationToken);

            if (membership == null)
            {
                membership = new TenantUserMembership
                {
                    TenantId = tenant.TenantId,
                    UserId = targetUser.Id,
                    Role = "StoreAdmin",
                    Status = MembershipStatus.Active,
                    AssignedAt = DateTime.UtcNow,
                    AssignedByUserId = reviewerId
                };
                await context.TenantUserMemberships.AddAsync(membership, cancellationToken);
            }
            else
            {
                membership.Status = MembershipStatus.Active;
                membership.RevokedAt = null;
                membership.AssignedAt = DateTime.UtcNow;
                membership.AssignedByUserId = reviewerId;
            }

            // Transition tenant to Active
            tenant.Status = TenantStatus.Active;
            tenant.ActivatedAt ??= DateTime.UtcNow;
            tenant.OwnerCustomerId = targetUser.Id;

            // Link to store request
            storeRequest.AssignedAdminUserId = targetUser.Id;
            storeRequest.AssignedAdminUser = targetUser;

            var auditLog = new TenantAuditLog
            {
                TenantId = tenant.TenantId,
                ActorUserId = reviewerId,
                Action = "STORE_ADMIN_ASSIGNED",
                Details = $"Assigned admin '{targetUser.Email}' (ID: {targetUser.Id}) to store '{tenant.StoreName}'. Tenant transitioned to Active.",
                IpAddress = command.RemoteIpAddress,
                CreatedAt = DateTime.UtcNow
            };
            await context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<StoreRequestDto>
            {
                Success = true,
                Message = "Store admin assigned successfully.",
                Content = TenantMapper.MapToStoreRequestDto(storeRequest)
            };
        }
    }
}
