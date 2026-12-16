using Application.DTO;
using Application.Features.DemoBookings.Commands;
using Application.Features.DemoBookings.Queries;
using Application.Features.Tenants.Commands;
using Application.Features.Tenants.Queries;
using Domain.Entities;
using FluentAssertions;
using InfraStructure.Context;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class Phase2DemoBookingTests
    {
        private ApplicationDbContext CreateInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task GetAvailableSlotsQuery_Returns_Valid_Consultation_Slots()
        {
            // Arrange
            var handler = new GetAvailableSlotsQueryHandler();
            var query = new GetAvailableSlotsQuery(DateTime.UtcNow.AddDays(1));

            // Act
            var result = await handler.Handle(query, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content.Should().NotBeEmpty();
            result.Content.Should().HaveCountGreaterThanOrEqualTo(4);

            foreach (var slot in result.Content!)
            {
                slot.SlotId.Should().NotBeNullOrWhiteSpace();
                slot.StartTime.Should().NotBeNullOrWhiteSpace();
                slot.EndTime.Should().NotBeNullOrWhiteSpace();
                slot.Label.Should().NotBeNullOrWhiteSpace();
            }
        }

        [Fact]
        public async Task CreateDemoBooking_Creates_Booking_And_Transitions_StoreRequest_Status_To_DemoScheduled()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();

            var storeRequest = new StoreRequest
            {
                StoreRequestId = 101,
                ReferenceNumber = "APP-20261104-ABCD",
                BusinessName = "Ramesh Kirana Store",
                StoreName = "Ramesh Kirana",
                BusinessCategory = "Kirana / Grocery",
                DesiredSlug = "ramesh-kirana",
                OwnerFirstName = "Ramesh",
                OwnerLastName = "Gupta",
                ContactEmail = "ramesh@example.com",
                ContactPhone = "9876543210",
                Status = StoreRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.StoreRequests.AddAsync(storeRequest);
            await dbContext.SaveChangesAsync();

            var handler = new CreateDemoBookingCommandHandler(dbContext);
            var command = new CreateDemoBookingCommand(new CreateDemoBookingDto
            {
                ReferenceNumber = "APP-20261104-ABCD",
                ScheduledDate = DateTime.UtcNow.AddDays(2).Date,
                ScheduledStartTime = "11:30:00",
                ScheduledEndTime = "12:15:00",
                MeetingFormat = "GoogleMeet",
                Notes = "Interested in FreshMart Kirana layout and barcode scanner integration."
            });

            // Act
            var response = await handler.Handle(command, CancellationToken.None);

            // Assert
            response.Should().NotBeNull();
            response.Success.Should().BeTrue();
            response.Content.Should().NotBeNull();
            response.Content!.ReferenceNumber.Should().Be("APP-20261104-ABCD");
            response.Content.Status.Should().Be(DemoBookingStatus.Scheduled.ToString());
            response.Content.MeetingLink.Should().NotBeNullOrWhiteSpace();

            // Verify StoreRequest transitioned to DemoScheduled
            var updatedStoreRequest = await dbContext.StoreRequests.FindAsync(101);
            updatedStoreRequest.Should().NotBeNull();
            updatedStoreRequest!.Status.Should().Be(StoreRequestStatus.DemoScheduled);

            // Verify DemoBooking was saved in database
            var savedBooking = await dbContext.DemoBookings.FirstOrDefaultAsync(b => b.StoreRequestId == 101);
            savedBooking.Should().NotBeNull();
            savedBooking!.MeetingFormat.Should().Be("GoogleMeet");
            savedBooking.OutcomeNotes.Should().Contain("FreshMart Kirana");
        }

        [Fact]
        public async Task CreateDemoBooking_With_Invalid_Reference_Fails_Gracefully()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var handler = new CreateDemoBookingCommandHandler(dbContext);
            var command = new CreateDemoBookingCommand(new CreateDemoBookingDto
            {
                ReferenceNumber = "APP-NON-EXISTENT",
                ScheduledDate = DateTime.UtcNow.AddDays(1).Date,
                ScheduledStartTime = "14:00:00",
                ScheduledEndTime = "14:45:00"
            });

            // Act
            var response = await handler.Handle(command, CancellationToken.None);

            // Assert
            response.Should().NotBeNull();
            response.Success.Should().BeFalse();
            response.Message.Should().Contain("No store application found");
        }

        [Fact]
        public async Task GetDemoBookingByReference_Returns_Scheduled_Booking()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();

            var storeRequest = new StoreRequest
            {
                StoreRequestId = 202,
                ReferenceNumber = "APP-20261104-XYZ9",
                BusinessName = "Urban Flavors Bistro",
                StoreName = "Urban Flavors",
                BusinessCategory = "Food / Restaurant",
                DesiredSlug = "urban-flavors",
                OwnerFirstName = "Priya",
                OwnerLastName = "Sharma",
                ContactEmail = "priya@urbanflavors.com",
                ContactPhone = "9812345678",
                Status = StoreRequestStatus.DemoScheduled,
                CreatedAt = DateTime.UtcNow
            };

            var demoBooking = new DemoBooking
            {
                BookingId = 55,
                StoreRequestId = 202,
                ScheduledDate = DateTime.UtcNow.AddDays(3).Date,
                ScheduledStartTime = new TimeSpan(15, 30, 0),
                ScheduledEndTime = new TimeSpan(16, 15, 0),
                MeetingFormat = "GoogleMeet",
                MeetingLink = "https://meet.google.com/duk-aan-demo",
                Status = DemoBookingStatus.Scheduled,
                OutcomeNotes = "Needs FOODLY layout with dine-in and takeaway options.",
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.StoreRequests.AddAsync(storeRequest);
            await dbContext.DemoBookings.AddAsync(demoBooking);
            await dbContext.SaveChangesAsync();

            var handler = new GetDemoBookingByReferenceQueryHandler(dbContext);
            var query = new GetDemoBookingByReferenceQuery("APP-20261104-XYZ9");

            // Act
            var response = await handler.Handle(query, CancellationToken.None);

            // Assert
            response.Should().NotBeNull();
            response.Success.Should().BeTrue();
            response.Content.Should().NotBeNull();
            response.Content!.BookingId.Should().Be(55);
            response.Content.ReferenceNumber.Should().Be("APP-20261104-XYZ9");
            response.Content.BusinessName.Should().Be("Urban Flavors Bistro");
            response.Content.MeetingLink.Should().Be("https://meet.google.com/duk-aan-demo");
            response.Content.Notes.Should().Contain("FOODLY layout");
        }

        [Fact]
        public async Task CheckSlugAvailability_Distinguishes_Reserved_Existing_And_Available_Slugs()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            await dbContext.Tenants.AddAsync(new Tenant
            {
                TenantId = 1,
                StoreName = "FreshMart Daily Kirana",
                Slug = "fresh-mart",
                Status = TenantStatus.Active,
                CreatedAt = DateTime.UtcNow
            });
            await dbContext.StoreRequests.AddAsync(new StoreRequest
            {
                StoreRequestId = 10,
                ReferenceNumber = "APP-20261105-0010",
                BusinessName = "Claimed Bakery",
                StoreName = "Claimed Bakery",
                DesiredSlug = "claimed-bakery",
                ContactEmail = "claimed@example.com",
                ContactPhone = "9988776655",
                OwnerFirstName = "Amit",
                OwnerLastName = "Kumar",
                Status = StoreRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();

            var handler = new CheckSlugAvailabilityQueryHandler(dbContext);

            // Act & Assert 1: Reserved keyword
            var reservedResult = await handler.Handle(new CheckSlugAvailabilityQuery("super-admin"), CancellationToken.None);
            reservedResult.Content.Should().NotBeNull();
            reservedResult.Content!.Available.Should().BeFalse();
            reservedResult.Content.Reason.Should().Contain("reserved platform keyword");

            // Act & Assert 2: Already active store slug
            var existingTenantResult = await handler.Handle(new CheckSlugAvailabilityQuery("fresh-mart"), CancellationToken.None);
            existingTenantResult.Content.Should().NotBeNull();
            existingTenantResult.Content!.Available.Should().BeFalse();
            existingTenantResult.Content.Reason.Should().Contain("already claimed by an active store");

            // Act & Assert 3: Already claimed by pending application
            var pendingAppResult = await handler.Handle(new CheckSlugAvailabilityQuery("claimed-bakery"), CancellationToken.None);
            pendingAppResult.Content.Should().NotBeNull();
            pendingAppResult.Content!.Available.Should().BeFalse();
            pendingAppResult.Content.Reason.Should().Contain("pending storefront application");

            // Act & Assert 4: Fresh, unreserved slug
            var availableResult = await handler.Handle(new CheckSlugAvailabilityQuery("sharma-sweets-shop"), CancellationToken.None);
            availableResult.Content.Should().NotBeNull();
            availableResult.Content!.Available.Should().BeTrue();
            availableResult.Content.Slug.Should().Be("sharma-sweets-shop");
        }

        [Fact]
        public async Task SubmitStoreApplication_Generates_Valid_Reference_And_Stores_Pending_Request()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var handler = new SubmitStoreApplicationCommandHandler(dbContext);
            var command = new SubmitStoreApplicationCommand(
                new CreateStoreRequestDto
                {
                    BusinessName = "Anand Kirana & General Store",
                    BusinessCategory = "Kirana / Grocery",
                    TaxIdOrRegistrationNumber = "27ABCDE1234F1Z5",
                    BusinessAddress = "Shop 12, Station Road, Pune",
                    WebsiteOrSocialUrl = "https://instagram.com/anandkirana",
                    EstimatedInventoryScale = "500-2000",
                    StoreName = "Anand Kirana",
                    DesiredSlug = "anand-kirana",
                    BusinessDescription = "Local neighbourhood grocery providing daily vegetables, grains, and essentials.",
                    OwnerFirstName = "Anand",
                    OwnerLastName = "Patil",
                    ContactEmail = "anand@anandkirana.in",
                    ContactPhone = "9823012345"
                },
                CurrentUserId: 0,
                CurrentUserEmail: null);

            // Act
            var response = await handler.Handle(command, CancellationToken.None);

            // Assert
            response.Should().NotBeNull();
            response.Success.Should().BeTrue();
            response.Content.Should().NotBeNull();
            response.Content!.ReferenceNumber.Should().StartWith("APP-");
            response.Content.Status.Should().Be(StoreRequestStatus.Pending);
            response.Content.DesiredSlug.Should().Be("anand-kirana");

            // Verify persistence in dbContext
            var savedRequest = await dbContext.StoreRequests.FirstOrDefaultAsync(r => r.DesiredSlug == "anand-kirana");
            savedRequest.Should().NotBeNull();
            savedRequest!.BusinessName.Should().Be("Anand Kirana & General Store");
            savedRequest.ContactPhone.Should().Be("9823012345");
            savedRequest.Status.Should().Be(StoreRequestStatus.Pending);
        }

        [Fact]
        public async Task GetApplicationStatus_Returns_Correct_Details_When_Credentials_Match()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var refNumber = "APP-20261105-TRK1";
            var email = "contact@boutiquefashion.com";

            await dbContext.StoreRequests.AddAsync(new StoreRequest
            {
                StoreRequestId = 301,
                ReferenceNumber = refNumber,
                BusinessName = "Modern Threads Boutique",
                StoreName = "Modern Threads",
                BusinessCategory = "Clothing / Fashion",
                DesiredSlug = "modern-threads",
                OwnerFirstName = "Neha",
                OwnerLastName = "Kapoor",
                ContactEmail = email,
                ContactPhone = "9876501234",
                Status = StoreRequestStatus.DemoScheduled,
                InquiryNotes = "Client requested multi-size and color variant showcase.",
                CreatedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();

            var handler = new GetApplicationStatusQueryHandler(dbContext);

            // Act 1: Correct reference and email
            var successQuery = new GetApplicationStatusQuery(refNumber, email);
            var successResult = await handler.Handle(successQuery, CancellationToken.None);

            // Assert 1
            successResult.Should().NotBeNull();
            successResult.Success.Should().BeTrue();
            successResult.Content.Should().NotBeNull();
            successResult.Content!.ReferenceNumber.Should().Be(refNumber);
            successResult.Content.Status.Should().Be(StoreRequestStatus.DemoScheduled);
            successResult.Content.BusinessName.Should().Be("Modern Threads Boutique");

            // Act 2: Mismatched email
            var failQuery = new GetApplicationStatusQuery(refNumber, "wrong-email@example.com");
            var failResult = await handler.Handle(failQuery, CancellationToken.None);

            // Assert 2
            failResult.Should().NotBeNull();
            failResult.Success.Should().BeFalse();
            failResult.Message.Should().Contain("No application found");
        }

        [Fact]
        public async Task ResubmitApplication_Updates_Details_And_Transitions_To_UnderReview()
        {
            // Arrange
            using var dbContext = CreateInMemoryDbContext();
            var refNumber = "APP-20261105-RES1";
            var email = "info@punjabirasoi.in";

            await dbContext.StoreRequests.AddAsync(new StoreRequest
            {
                StoreRequestId = 401,
                ReferenceNumber = refNumber,
                BusinessName = "Punjabi Rasoi Kitchen",
                StoreName = "Punjabi Rasoi",
                BusinessCategory = "Food / Restaurant",
                DesiredSlug = "punjabi-rasoi",
                OwnerFirstName = "Harpreet",
                OwnerLastName = "Singh",
                ContactEmail = email,
                ContactPhone = "9811122233",
                Status = StoreRequestStatus.InformationRequired,
                AdminNotes = "Please submit valid FSSAI food license number.",
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            });
            await dbContext.SaveChangesAsync();

            var handler = new ResubmitApplicationCommandHandler(dbContext);
            var command = new ResubmitApplicationCommand(
                refNumber,
                new ResubmitStoreRequestDto
                {
                    ContactEmail = email,
                    TaxIdOrRegistrationNumber = "FSSAI-12345678901234",
                    ApplicantNotes = "Attached FSSAI license number FSSAI-12345678901234 as requested."
                });

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Content.Should().NotBeNull();
            result.Content!.Status.Should().Be(StoreRequestStatus.UnderReview);
            result.Content.ResubmittedAt.Should().NotBeNull();

            // Verify in database
            var updated = await dbContext.StoreRequests.FindAsync(401);
            updated.Should().NotBeNull();
            updated!.Status.Should().Be(StoreRequestStatus.UnderReview);
            updated.TaxIdOrRegistrationNumber.Should().Be("FSSAI-12345678901234");
            updated.AdminNotes.Should().Contain("Applicant Resubmission");
        }
    }
}
