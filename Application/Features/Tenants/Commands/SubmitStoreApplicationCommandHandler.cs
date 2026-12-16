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
    public class SubmitStoreApplicationCommandHandler(IApplicationDbcontext context)
        : IRequestHandler<SubmitStoreApplicationCommand, GenericResponse<StoreRequestDto>>
    {
        public async Task<GenericResponse<StoreRequestDto>> Handle(SubmitStoreApplicationCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;

            if (string.IsNullOrWhiteSpace(request.BusinessName) ||
                string.IsNullOrWhiteSpace(request.StoreName) ||
                string.IsNullOrWhiteSpace(request.DesiredSlug) ||
                string.IsNullOrWhiteSpace(request.ContactEmail) ||
                string.IsNullOrWhiteSpace(request.ContactPhone) ||
                string.IsNullOrWhiteSpace(request.OwnerFirstName) ||
                string.IsNullOrWhiteSpace(request.OwnerLastName))
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = "All required business identity, storefront details, and owner contact fields must be provided."
                };
            }

            var slug = request.DesiredSlug.Trim().ToLowerInvariant();

            var tenantExists = await context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == slug, cancellationToken);

            if (tenantExists)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Store slug '{slug}' is already taken by an active store."
                };
            }

            var pendingRequestExists = await context.StoreRequests
                .AnyAsync(r => r.DesiredSlug == slug && (r.Status == StoreRequestStatus.Pending || r.Status == StoreRequestStatus.UnderReview || r.Status == StoreRequestStatus.Approved || r.Status == StoreRequestStatus.InformationRequired), cancellationToken);

            if (pendingRequestExists)
            {
                return new GenericResponse<StoreRequestDto>
                {
                    Success = false,
                    Message = $"Store slug '{slug}' has already been claimed by another application."
                };
            }

            var currentUserId = command.CurrentUserId;
            var currentUserEmail = command.CurrentUserEmail;
            var referenceNumber = $"APP-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

            var storeRequest = new StoreRequest
            {
                ReferenceNumber = referenceNumber,
                BusinessName = request.BusinessName.Trim(),
                BusinessCategory = !string.IsNullOrWhiteSpace(request.BusinessCategory) ? request.BusinessCategory.Trim() : "General Apparel",
                TaxIdOrRegistrationNumber = request.TaxIdOrRegistrationNumber?.Trim(),
                BusinessAddress = request.BusinessAddress?.Trim(),
                WebsiteOrSocialUrl = request.WebsiteOrSocialUrl?.Trim(),
                EstimatedInventoryScale = request.EstimatedInventoryScale?.Trim(),
                StoreName = request.StoreName.Trim(),
                DesiredSlug = slug,
                CustomDomain = request.CustomDomain?.Trim().ToLowerInvariant(),
                LogoUrl = request.LogoUrl?.Trim(),
                BusinessDescription = request.BusinessDescription?.Trim(),
                OwnerFirstName = request.OwnerFirstName.Trim(),
                OwnerLastName = request.OwnerLastName.Trim(),
                ContactEmail = request.ContactEmail.Trim(),
                ContactPhone = request.ContactPhone.Trim(),
                RequesterUserId = currentUserId > 0 ? currentUserId : (request.RequesterUserId > 0 ? request.RequesterUserId : null),
                RequesterEmail = !string.IsNullOrWhiteSpace(currentUserEmail) && currentUserEmail != "unknown@dukaanonline.com" ? currentUserEmail : request.ContactEmail.Trim(),
                SelectedSellingCategoriesJson = request.SelectedCategoryIds != null && request.SelectedCategoryIds.Count > 0
                    ? System.Text.Json.JsonSerializer.Serialize(request.SelectedCategoryIds)
                    : null,
                Status = StoreRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            await context.StoreRequests.AddAsync(storeRequest, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<StoreRequestDto>
            {
                Success = true,
                Message = "Store application submitted successfully.",
                Content = TenantMapper.MapToStoreRequestDto(storeRequest)
            };
        }
    }
}
