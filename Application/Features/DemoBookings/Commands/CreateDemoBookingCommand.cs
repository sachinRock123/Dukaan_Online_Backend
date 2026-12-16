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
    public record CreateDemoBookingCommand(CreateDemoBookingDto Booking) : IRequest<GenericResponse<DemoBookingDto>>;

    public class CreateDemoBookingCommandHandler : IRequestHandler<CreateDemoBookingCommand, GenericResponse<DemoBookingDto>>
    {
        private readonly IApplicationDbcontext _dbContext;

        public CreateDemoBookingCommandHandler(IApplicationDbcontext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<GenericResponse<DemoBookingDto>> Handle(CreateDemoBookingCommand request, CancellationToken cancellationToken)
        {
            if (request.Booking == null)
            {
                return new GenericResponse<DemoBookingDto>
                {
                    Success = false,
                    Message = "Booking details cannot be null."
                };
            }

            if (string.IsNullOrWhiteSpace(request.Booking.ReferenceNumber))
            {
                return new GenericResponse<DemoBookingDto>
                {
                    Success = false,
                    Message = "A valid application reference number is required."
                };
            }

            var storeRequest = await _dbContext.StoreRequests
                .FirstOrDefaultAsync(r => r.ReferenceNumber == request.Booking.ReferenceNumber.Trim(), cancellationToken);

            if (storeRequest == null)
            {
                return new GenericResponse<DemoBookingDto>
                {
                    Success = false,
                    Message = $"No store application found for reference number '{request.Booking.ReferenceNumber}'."
                };
            }

            if (!TimeSpan.TryParse(request.Booking.ScheduledStartTime, out var startTime))
            {
                startTime = new TimeSpan(11, 0, 0);
            }

            if (!TimeSpan.TryParse(request.Booking.ScheduledEndTime, out var endTime))
            {
                endTime = startTime.Add(TimeSpan.FromMinutes(45));
            }

            var booking = new DemoBooking
            {
                StoreRequestId = storeRequest.StoreRequestId,
                ScheduledDate = request.Booking.ScheduledDate.Date,
                ScheduledStartTime = startTime,
                ScheduledEndTime = endTime,
                MeetingFormat = string.IsNullOrWhiteSpace(request.Booking.MeetingFormat) ? "GoogleMeet" : request.Booking.MeetingFormat,
                MeetingLink = "https://meet.google.com/duk-aan-demo",
                Status = DemoBookingStatus.Scheduled,
                OutcomeNotes = request.Booking.Notes,
                CreatedAt = DateTime.UtcNow
            };

            await _dbContext.DemoBookings.AddAsync(booking, cancellationToken);

            // Update application status to DemoScheduled
            storeRequest.Status = StoreRequestStatus.DemoScheduled;

            await _dbContext.SaveChangesAsync(cancellationToken);

            var dto = new DemoBookingDto
            {
                BookingId = booking.BookingId,
                StoreRequestId = storeRequest.StoreRequestId,
                ReferenceNumber = storeRequest.ReferenceNumber ?? string.Empty,
                BusinessName = storeRequest.BusinessName ?? string.Empty,
                ScheduledDate = booking.ScheduledDate,
                ScheduledStartTime = booking.ScheduledStartTime.ToString(@"hh\:mm"),
                ScheduledEndTime = booking.ScheduledEndTime.ToString(@"hh\:mm"),
                MeetingFormat = booking.MeetingFormat,
                MeetingLink = booking.MeetingLink,
                Status = booking.Status.ToString(),
                Notes = booking.OutcomeNotes,
                CreatedAt = booking.CreatedAt
            };

            return new GenericResponse<DemoBookingDto>
            {
                Content = dto,
                Success = true,
                Message = "Consultation demo scheduled successfully."
            };
        }
    }
}
