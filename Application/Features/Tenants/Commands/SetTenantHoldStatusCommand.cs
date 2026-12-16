using Application.DTO;
using Application.Features.Tenants.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Commands
{
    public record SetTenantHoldStatusCommand(
        int TenantId,
        TenantHoldRequestDto Request,
        int AdminUserId,
        string? RemoteIpAddress = null) : IRequest<GenericResponse<TenantDto>>;

    public class SetTenantHoldStatusCommandHandler : IRequestHandler<SetTenantHoldStatusCommand, GenericResponse<TenantDto>>
    {
        private readonly IApplicationDbcontext _context;
        private readonly IMemoryCache? _cache;

        public SetTenantHoldStatusCommandHandler(IApplicationDbcontext context, IMemoryCache? cache = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _cache = cache;
        }

        public async Task<GenericResponse<TenantDto>> Handle(SetTenantHoldStatusCommand command, CancellationToken cancellationToken)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .FirstOrDefaultAsync(t => t.TenantId == command.TenantId, cancellationToken);

            if (tenant == null)
            {
                return new GenericResponse<TenantDto>
                {
                    Success = false,
                    Message = $"Tenant #{command.TenantId} not found."
                };
            }

            var previousState = new
            {
                Status = tenant.Status.ToString(),
                tenant.SuspendedAt,
                tenant.SuspensionReason,
                tenant.SuspensionNotes,
                tenant.SuspendedByUserId
            };
            var previousStateJson = System.Text.Json.JsonSerializer.Serialize(previousState);

            if (command.Request.PutOnHold)
            {
                if (string.IsNullOrWhiteSpace(command.Request.Reason))
                {
                    return new GenericResponse<TenantDto>
                    {
                        Success = false,
                        Message = "A mandatory suspension/hold reason must be provided."
                    };
                }

                tenant.Status = TenantStatus.OnHold;
                tenant.SuspendedAt = DateTime.UtcNow;
                tenant.SuspensionReason = command.Request.Reason.Trim();
                tenant.SuspensionNotes = command.Request.Notes?.Trim();
                tenant.SuspendedByUserId = command.AdminUserId;

                var newState = new
                {
                    Status = tenant.Status.ToString(),
                    tenant.SuspendedAt,
                    tenant.SuspensionReason,
                    tenant.SuspensionNotes,
                    tenant.SuspendedByUserId,
                    OperatorId = command.AdminUserId
                };

                // Log audit entry
                var log = new TenantAuditLog
                {
                    TenantId = tenant.TenantId,
                    Action = "WEBSITE_HOLD",
                    ActorUserId = command.AdminUserId,
                    Details = $"Store '{tenant.StoreName}' (ID: {tenant.TenantId}) placed On Hold. Reason: {command.Request.Reason}. Notes: {command.Request.Notes}",
                    IpAddress = command.RemoteIpAddress ?? "internal",
                    PreviousStateJson = previousStateJson,
                    NewStateJson = System.Text.Json.JsonSerializer.Serialize(newState),
                    CreatedAt = DateTime.UtcNow
                };
                await _context.TenantAuditLogs.AddAsync(log, cancellationToken);
            }
            else
            {
                tenant.Status = TenantStatus.Active;
                tenant.SuspendedAt = null;
                tenant.SuspensionReason = null;
                tenant.SuspensionNotes = null;
                tenant.SuspendedByUserId = null;

                var newState = new
                {
                    Status = tenant.Status.ToString(),
                    tenant.SuspendedAt,
                    tenant.SuspensionReason,
                    tenant.SuspensionNotes,
                    tenant.SuspendedByUserId,
                    OperatorId = command.AdminUserId
                };

                // Log audit entry
                var log = new TenantAuditLog
                {
                    TenantId = tenant.TenantId,
                    Action = "WEBSITE_REACTIVATED",
                    ActorUserId = command.AdminUserId,
                    Details = $"Store '{tenant.StoreName}' (ID: {tenant.TenantId}) reactivated from hold by Super Administrator.",
                    IpAddress = command.RemoteIpAddress ?? "internal",
                    PreviousStateJson = previousStateJson,
                    NewStateJson = System.Text.Json.JsonSerializer.Serialize(newState),
                    CreatedAt = DateTime.UtcNow
                };
                await _context.TenantAuditLogs.AddAsync(log, cancellationToken);
            }

            await _context.SaveChangesAsync(cancellationToken);

            // Immediate cache invalidation so storefront status takes effect instantly
            if (_cache != null)
            {
                _cache.Remove($"tenant:id:{tenant.TenantId}");
                if (!string.IsNullOrWhiteSpace(tenant.Slug))
                {
                    _cache.Remove($"tenant:slug:{tenant.Slug.ToLowerInvariant()}");
                }
                if (!string.IsNullOrWhiteSpace(tenant.CustomDomain))
                {
                    _cache.Remove($"tenant:host:{tenant.CustomDomain.ToLowerInvariant()}");
                }
                _cache.Remove("tenant:default");
            }

            return new GenericResponse<TenantDto>
            {
                Content = TenantMapper.MapToDto(tenant),
                Success = true,
                Message = command.Request.PutOnHold
                    ? $"Store '{tenant.StoreName}' has been placed ON HOLD. Storefront access is immediately disabled while seller login is preserved."
                    : $"Store '{tenant.StoreName}' has been reactivated successfully."
            };
        }
    }
}
