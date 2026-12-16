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
    public class CreateTenantCommandHandler(IApplicationDbcontext context)
        : IRequestHandler<CreateTenantCommand, GenericResponse<TenantDto>>
    {
        public async Task<GenericResponse<TenantDto>> Handle(CreateTenantCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;
            var slug = request.Slug.Trim().ToLowerInvariant();

            var exists = await context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == slug, cancellationToken);

            if (exists)
            {
                return new GenericResponse<TenantDto>
                {
                    Success = false,
                    Message = $"Tenant slug '{slug}' is already taken."
                };
            }

            var tenant = new Tenant
            {
                Slug = slug,
                StoreName = request.StoreName.Trim(),
                CustomDomain = string.IsNullOrWhiteSpace(request.CustomDomain) ? null : request.CustomDomain.Trim().ToLowerInvariant(),
                OwnerCustomerId = request.OwnerCustomerId,
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            await context.Tenants.AddAsync(tenant, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            var settings = new TenantSettings
            {
                TenantId = tenant.TenantId,
                LogoUrl = request.LogoUrl,
                PrimaryColor = !string.IsNullOrWhiteSpace(request.PrimaryColor) ? request.PrimaryColor : "#111827",
                AccentColor = !string.IsNullOrWhiteSpace(request.AccentColor) ? request.AccentColor : "#1d4ed8",
                BackgroundColor = "#f8f9fb",
                Currency = "INR",
                FreeShippingThreshold = 500m,
                DefaultShippingFee = 50m,
                TaxPercentage = 18m
            };

            await context.TenantSettings.AddAsync(settings, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            tenant.Settings = settings;

            return new GenericResponse<TenantDto>
            {
                Success = true,
                Message = "Tenant created successfully.",
                Content = TenantMapper.MapToDto(tenant)
            };
        }
    }
}
