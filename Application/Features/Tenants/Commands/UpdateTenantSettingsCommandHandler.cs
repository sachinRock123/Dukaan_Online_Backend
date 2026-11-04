using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public class UpdateTenantSettingsCommandHandler(
        IApplicationDbcontext context,
        ITenantContext tenantContext)
        : IRequestHandler<UpdateTenantSettingsCommand, GenericResponse<TenantSettingsDto>>
    {
        public async Task<GenericResponse<TenantSettingsDto>> Handle(UpdateTenantSettingsCommand command, CancellationToken cancellationToken)
        {
            var tenantId = command.TenantId ?? tenantContext.CurrentTenantId ?? 1;

            if (!command.IsSuperAdmin)
            {
                var isStoreAdmin = await context.TenantUserMemberships
                    .AnyAsync(m => m.TenantId == tenantId && m.UserId == command.CurrentUserId && m.Role == "StoreAdmin" && m.Status == MembershipStatus.Active, cancellationToken);
                if (!isStoreAdmin)
                {
                    return new GenericResponse<TenantSettingsDto>
                    {
                        Success = false,
                        Message = "Forbidden: You are not authorized to modify settings for this store."
                    };
                }
            }

            var settings = await context.TenantSettings
                .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

            if (settings == null)
            {
                var tenantExists = await context.Tenants
                    .IgnoreQueryFilters()
                    .AnyAsync(t => t.TenantId == tenantId, cancellationToken);

                if (!tenantExists)
                {
                    return new GenericResponse<TenantSettingsDto>
                    {
                        Success = false,
                        Message = $"Tenant with ID {tenantId} not found."
                    };
                }

                settings = new TenantSettings
                {
                    TenantId = tenantId
                };
                await context.TenantSettings.AddAsync(settings, cancellationToken);
            }

            TenantMapper.ApplySettingsUpdate(settings, command.Request);

            var auditLog = new TenantAuditLog
            {
                TenantId = tenantId,
                ActorUserId = command.CurrentUserId,
                Action = "SETTINGS_UPDATED",
                Details = $"Updated tenant #{tenantId} store settings.",
                IpAddress = command.RemoteIpAddress,
                CreatedAt = DateTime.UtcNow
            };
            await context.TenantAuditLogs.AddAsync(auditLog, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<TenantSettingsDto>
            {
                Success = true,
                Message = "Tenant settings updated successfully.",
                Content = TenantMapper.MapToSettingsDto(settings)
            };
        }
    }
}
