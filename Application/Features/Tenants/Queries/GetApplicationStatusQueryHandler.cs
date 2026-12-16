using Application.DTO;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Tenants.Queries
{
    public class GetApplicationStatusQueryHandler(IApplicationDbcontext context)
        : IRequestHandler<GetApplicationStatusQuery, GenericResponse<StoreApplicationStatusDto>>
    {
        public async Task<GenericResponse<StoreApplicationStatusDto>> Handle(GetApplicationStatusQuery request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.ReferenceNumber) || string.IsNullOrWhiteSpace(request.Email))
            {
                return new GenericResponse<StoreApplicationStatusDto>
                {
                    Success = false,
                    Message = "Both Reference Number and Contact Email are required to query application status."
                };
            }

            var cleanRef = request.ReferenceNumber.Trim().ToUpperInvariant();
            var cleanEmail = request.Email.Trim().ToLowerInvariant();

            var req = await context.StoreRequests
                .Include(r => r.CreatedTenant)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.ReferenceNumber == cleanRef && r.ContactEmail.ToLower() == cleanEmail, cancellationToken);

            if (req == null)
            {
                return new GenericResponse<StoreApplicationStatusDto>
                {
                    Success = false,
                    Message = $"No application found matching reference '{cleanRef}' and email '{cleanEmail}'."
                };
            }

            var statusDto = new StoreApplicationStatusDto
            {
                ReferenceNumber = req.ReferenceNumber ?? string.Empty,
                StoreName = req.StoreName ?? string.Empty,
                DesiredSlug = req.DesiredSlug ?? string.Empty,
                BusinessName = req.BusinessName ?? string.Empty,
                BusinessCategory = req.BusinessCategory ?? string.Empty,
                Status = req.Status,
                InquiryNotes = req.InquiryNotes,
                RejectionReason = req.RejectionReason,
                AdminNotes = req.AdminNotes,
                CreatedAt = req.CreatedAt,
                ReviewedAt = req.ReviewedAt,
                ResubmittedAt = req.ResubmittedAt,
                CreatedTenantSlug = req.CreatedTenant?.Slug,
                CustomDomain = req.CustomDomain
            };

            return new GenericResponse<StoreApplicationStatusDto>
            {
                Success = true,
                Message = "Application status retrieved successfully.",
                Content = statusDto
            };
        }
    }
}
