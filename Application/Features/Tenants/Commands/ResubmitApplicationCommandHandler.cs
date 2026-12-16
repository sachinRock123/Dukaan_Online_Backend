using Application.DTO;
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
    public class ResubmitApplicationCommandHandler(IApplicationDbcontext context)
        : IRequestHandler<ResubmitApplicationCommand, GenericResponse<StoreApplicationStatusDto>>
    {
        public async Task<GenericResponse<StoreApplicationStatusDto>> Handle(ResubmitApplicationCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;
            var referenceNumber = command.ReferenceNumber;

            if (string.IsNullOrWhiteSpace(referenceNumber) || string.IsNullOrWhiteSpace(request.ContactEmail))
            {
                return new GenericResponse<StoreApplicationStatusDto>
                {
                    Success = false,
                    Message = "Reference number and contact email are required."
                };
            }

            var cleanRef = referenceNumber.Trim().ToUpperInvariant();
            var cleanEmail = request.ContactEmail.Trim().ToLowerInvariant();

            var req = await context.StoreRequests
                .Include(r => r.CreatedTenant)
                .FirstOrDefaultAsync(r => r.ReferenceNumber == cleanRef && r.ContactEmail.ToLower() == cleanEmail, cancellationToken);

            if (req == null)
            {
                return new GenericResponse<StoreApplicationStatusDto>
                {
                    Success = false,
                    Message = "Application not found or contact email does not match."
                };
            }

            if (req.Status != StoreRequestStatus.InformationRequired && req.Status != StoreRequestStatus.Pending)
            {
                return new GenericResponse<StoreApplicationStatusDto>
                {
                    Success = false,
                    Message = $"Application is currently {req.Status} and cannot be modified."
                };
            }

            if (!string.IsNullOrWhiteSpace(request.BusinessName)) req.BusinessName = request.BusinessName.Trim();
            if (!string.IsNullOrWhiteSpace(request.BusinessCategory)) req.BusinessCategory = request.BusinessCategory.Trim();
            if (request.TaxIdOrRegistrationNumber != null) req.TaxIdOrRegistrationNumber = request.TaxIdOrRegistrationNumber.Trim();
            if (request.BusinessAddress != null) req.BusinessAddress = request.BusinessAddress.Trim();
            if (request.WebsiteOrSocialUrl != null) req.WebsiteOrSocialUrl = request.WebsiteOrSocialUrl.Trim();
            if (request.EstimatedInventoryScale != null) req.EstimatedInventoryScale = request.EstimatedInventoryScale.Trim();
            if (!string.IsNullOrWhiteSpace(request.StoreName)) req.StoreName = request.StoreName.Trim();
            if (request.CustomDomain != null) req.CustomDomain = request.CustomDomain.Trim().ToLowerInvariant();
            if (request.BusinessDescription != null) req.BusinessDescription = request.BusinessDescription.Trim();
            if (!string.IsNullOrWhiteSpace(request.OwnerFirstName)) req.OwnerFirstName = request.OwnerFirstName.Trim();
            if (!string.IsNullOrWhiteSpace(request.OwnerLastName)) req.OwnerLastName = request.OwnerLastName.Trim();
            if (!string.IsNullOrWhiteSpace(request.ContactPhone)) req.ContactPhone = request.ContactPhone.Trim();

            if (!string.IsNullOrWhiteSpace(request.ApplicantNotes))
            {
                req.AdminNotes = string.IsNullOrWhiteSpace(req.AdminNotes)
                    ? $"[Applicant Resubmission {DateTime.UtcNow:g}]: {request.ApplicantNotes.Trim()}"
                    : $"{req.AdminNotes}\n\n[Applicant Resubmission {DateTime.UtcNow:g}]: {request.ApplicantNotes.Trim()}";
            }

            req.Status = StoreRequestStatus.UnderReview;
            req.ResubmittedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);

            return new GenericResponse<StoreApplicationStatusDto>
            {
                Success = true,
                Message = "Application resubmitted successfully.",
                Content = new StoreApplicationStatusDto
                {
                    ReferenceNumber = req.ReferenceNumber,
                    StoreName = req.StoreName,
                    DesiredSlug = req.DesiredSlug,
                    BusinessName = req.BusinessName,
                    BusinessCategory = req.BusinessCategory,
                    Status = req.Status,
                    InquiryNotes = req.InquiryNotes,
                    RejectionReason = req.RejectionReason,
                    AdminNotes = req.AdminNotes,
                    CreatedAt = req.CreatedAt,
                    ReviewedAt = req.ReviewedAt,
                    ResubmittedAt = req.ResubmittedAt,
                    CreatedTenantSlug = req.CreatedTenant?.Slug,
                    CustomDomain = req.CustomDomain
                }
            };
        }
    }
}
