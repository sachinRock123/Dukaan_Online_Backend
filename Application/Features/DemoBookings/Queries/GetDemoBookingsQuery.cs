using Application.DTO;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.DemoBookings.Queries
{
    public record GetAvailableSlotsQuery(DateTime? Date) : IRequest<GenericResponse<IEnumerable<AvailableSlotDto>>>;

    public class GetAvailableSlotsQueryHandler : IRequestHandler<GetAvailableSlotsQuery, GenericResponse<IEnumerable<AvailableSlotDto>>>
    {
        public Task<GenericResponse<IEnumerable<AvailableSlotDto>>> Handle(GetAvailableSlotsQuery request, CancellationToken cancellationToken)
        {
            var slots = new List<AvailableSlotDto>
            {
                new AvailableSlotDto { SlotId = "slot-1000", StartTime = "10:00:00", EndTime = "10:45:00", Label = "10:00 AM – 10:45 AM" },
                new AvailableSlotDto { SlotId = "slot-1130", StartTime = "11:30:00", EndTime = "12:15:00", Label = "11:30 AM – 12:15 PM" },
                new AvailableSlotDto { SlotId = "slot-1400", StartTime = "14:00:00", EndTime = "14:45:00", Label = "02:00 PM – 02:45 PM" },
                new AvailableSlotDto { SlotId = "slot-1530", StartTime = "15:30:00", EndTime = "16:15:00", Label = "03:30 PM – 04:15 PM" },
                new AvailableSlotDto { SlotId = "slot-1700", StartTime = "17:00:00", EndTime = "17:45:00", Label = "05:00 PM – 05:45 PM" }
            };

            return Task.FromResult(new GenericResponse<IEnumerable<AvailableSlotDto>>
            {
                Content = slots,
                Success = true,
                Message = "Available consultation slots retrieved."
            });
        }
    }

    public record GetDemoBookingByReferenceQuery(string ReferenceNumber) : IRequest<GenericResponse<DemoBookingDto>>;

    public class GetDemoBookingByReferenceQueryHandler : IRequestHandler<GetDemoBookingByReferenceQuery, GenericResponse<DemoBookingDto>>
    {
        private readonly IApplicationDbcontext _dbContext;

        public GetDemoBookingByReferenceQueryHandler(IApplicationDbcontext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<GenericResponse<DemoBookingDto>> Handle(GetDemoBookingByReferenceQuery request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.ReferenceNumber))
            {
                return new GenericResponse<DemoBookingDto>
                {
                    Success = false,
                    Message = "Reference number is required."
                };
            }

            var storeRequest = await _dbContext.StoreRequests
                .FirstOrDefaultAsync(r => r.ReferenceNumber == request.ReferenceNumber.Trim(), cancellationToken);

            if (storeRequest == null)
            {
                return new GenericResponse<DemoBookingDto>
                {
                    Success = false,
                    Message = "Store request not found."
                };
            }

            var booking = await _dbContext.DemoBookings
                .Where(b => b.StoreRequestId == storeRequest.StoreRequestId)
                .OrderByDescending(b => b.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (booking == null)
            {
                return new GenericResponse<DemoBookingDto>
                {
                    Success = false,
                    Message = "No demo scheduled yet for this application."
                };
            }

            var dto = new DemoBookingDto
            {
                BookingId = booking.BookingId,
                StoreRequestId = storeRequest.StoreRequestId,
                ReferenceNumber = storeRequest.ReferenceNumber ?? string.Empty,
                BusinessName = storeRequest.BusinessName ?? string.Empty,
                BusinessCategory = storeRequest.BusinessCategory ?? string.Empty,
                ContactEmail = storeRequest.ContactEmail ?? string.Empty,
                ContactPhone = storeRequest.ContactPhone ?? string.Empty,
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
                Message = "Demo booking retrieved."
            };
        }
    }

    public record GetAllDemoBookingsQuery(DemoBookingStatus? Status = null) : IRequest<GenericResponse<IEnumerable<DemoBookingDto>>>;

    public class GetAllDemoBookingsQueryHandler : IRequestHandler<GetAllDemoBookingsQuery, GenericResponse<IEnumerable<DemoBookingDto>>>
    {
        private readonly IApplicationDbcontext _dbContext;

        public GetAllDemoBookingsQueryHandler(IApplicationDbcontext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<GenericResponse<IEnumerable<DemoBookingDto>>> Handle(GetAllDemoBookingsQuery request, CancellationToken cancellationToken)
        {
            var query = _dbContext.DemoBookings
                .Include(b => b.StoreRequest)
                .AsQueryable();

            if (request.Status.HasValue)
            {
                query = query.Where(b => b.Status == request.Status.Value);
            }

            var rawBookings = await query
                .OrderBy(b => b.ScheduledDate)
                .ToListAsync(cancellationToken);

            var bookings = rawBookings
                .OrderBy(b => b.ScheduledDate)
                .ThenBy(b => b.ScheduledStartTime)
                .ToList();

            var dtos = bookings.Select(b => new DemoBookingDto
            {
                BookingId = b.BookingId,
                StoreRequestId = b.StoreRequestId,
                ReferenceNumber = b.StoreRequest?.ReferenceNumber ?? string.Empty,
                BusinessName = b.StoreRequest?.BusinessName ?? string.Empty,
                BusinessCategory = b.StoreRequest?.BusinessCategory ?? string.Empty,
                ContactEmail = b.StoreRequest?.ContactEmail ?? string.Empty,
                ContactPhone = b.StoreRequest?.ContactPhone ?? string.Empty,
                ScheduledDate = b.ScheduledDate,
                ScheduledStartTime = b.ScheduledStartTime.ToString(@"hh\:mm"),
                ScheduledEndTime = b.ScheduledEndTime.ToString(@"hh\:mm"),
                MeetingFormat = b.MeetingFormat,
                MeetingLink = b.MeetingLink,
                Status = b.Status.ToString(),
                Notes = b.OutcomeNotes,
                CreatedAt = b.CreatedAt
            });

            return new GenericResponse<IEnumerable<DemoBookingDto>>
            {
                Content = dtos,
                Success = true,
                Message = "Demo bookings retrieved successfully."
            };
        }
    }
}
