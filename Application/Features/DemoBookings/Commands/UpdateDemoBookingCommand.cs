using Application.DTO;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.DemoBookings.Commands
{
    public record UpdateDemoBookingCommand(
        int BookingId,
        UpdateDemoBookingDto UpdateDto,
        int? ConsultantUserId = null) : IRequest<GenericResponse<DemoBookingDto>>;

    public class UpdateDemoBookingCommandHandler : IRequestHandler<UpdateDemoBookingCommand, GenericResponse<DemoBookingDto>>
    {
        private readonly IApplicationDbcontext _dbContext;

        public UpdateDemoBookingCommandHandler(IApplicationDbcontext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<GenericResponse<DemoBookingDto>> Handle(UpdateDemoBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _dbContext.DemoBookings
                .Include(b => b.StoreRequest)
                .FirstOrDefaultAsync(b => b.BookingId == request.BookingId, cancellationToken);

            if (booking == null)
            {
                return new GenericResponse<DemoBookingDto>
                {
                    Success = false,
                    Message = $"Demo booking #{request.BookingId} not found."
                };
            }

            booking.Status = request.UpdateDto.Status;
            if (!string.IsNullOrWhiteSpace(request.UpdateDto.Notes))
            {
                booking.OutcomeNotes = request.UpdateDto.Notes;
            }
            if (!string.IsNullOrWhiteSpace(request.UpdateDto.MeetingLink))
            {
                booking.MeetingLink = request.UpdateDto.MeetingLink;
            }
            if (request.ConsultantUserId.HasValue)
            {
                booking.ConsultantUserId = request.ConsultantUserId;
            }

            // Sync with StoreRequest status
            if (booking.StoreRequest != null)
            {
                if (request.UpdateDto.Status == DemoBookingStatus.Completed)
                {
                    booking.StoreRequest.Status = StoreRequestStatus.DemoCompleted;
                }
                else if (request.UpdateDto.Status == DemoBookingStatus.Rescheduled)
                {
                    booking.StoreRequest.Status = StoreRequestStatus.DemoScheduled;
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            var dto = new DemoBookingDto
            {
                BookingId = booking.BookingId,
                StoreRequestId = booking.StoreRequestId,
                ReferenceNumber = booking.StoreRequest?.ReferenceNumber ?? string.Empty,
                BusinessName = booking.StoreRequest?.BusinessName ?? string.Empty,
                BusinessCategory = booking.StoreRequest?.BusinessCategory ?? string.Empty,
                ContactEmail = booking.StoreRequest?.ContactEmail ?? string.Empty,
                ContactPhone = booking.StoreRequest?.ContactPhone ?? string.Empty,
                ScheduledDate = booking.ScheduledDate,
                ScheduledStartTime = booking.ScheduledStartTime.ToString(@"hh\:mm"),
                ScheduledEndTime = booking.ScheduledEndTime.ToString(@"hh\:mm"),
                MeetingFormat = booking.MeetingFormat,
                MeetingLink = booking.MeetingLink,
                Status = booking.Status.ToString(),
                Notes = booking.OutcomeNotes,
                RecommendedTemplate = request.UpdateDto.RecommendedTemplate,
                CreatedAt = booking.CreatedAt
            };

            return new GenericResponse<DemoBookingDto>
            {
                Content = dto,
                Success = true,
                Message = "Demo booking updated successfully."
            };
        }
    }
}
