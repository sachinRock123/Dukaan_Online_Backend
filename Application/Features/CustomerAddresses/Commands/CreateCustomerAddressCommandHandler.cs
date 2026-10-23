using Application.Features.CustomerAddresses.Mappers;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Commands
{
    public class CreateCustomerAddressCommandHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<CreateCustomerAddressCommand, GenericResponse<CustomerAddressDto>>
    {
        public async Task<GenericResponse<CustomerAddressDto>> Handle(CreateCustomerAddressCommand command, CancellationToken cancellationToken)
        {
            var customerId = command.CustomerId;
            var addressDto = command.AddressDto;

            if (!CustomerAddressMappingExtensions.IsValidAddress(addressDto))
            {
                return new GenericResponse<CustomerAddressDto>
                {
                    Success = false,
                    Message = "Please fill all required address fields."
                };
            }

            var hasExistingAddress = await dbContext.CustomerAddresses
                .AnyAsync(address => address.CustomerId == customerId, cancellationToken);

            if (addressDto.IsDefault || !hasExistingAddress)
            {
                var existingDefaults = await dbContext.CustomerAddresses
                    .Where(address => address.CustomerId == customerId && address.IsDefault)
                    .ToListAsync(cancellationToken);

                foreach (var def in existingDefaults)
                {
                    def.IsDefault = false;
                }
            }

            var now = DateTime.UtcNow;
            var address = new CustomerAddress
            {
                CustomerId = customerId,
                FullName = addressDto.FullName.Trim(),
                Phone = addressDto.Phone.Trim(),
                Pincode = addressDto.Pincode.Trim(),
                Locality = addressDto.Locality.Trim(),
                AddressLine1 = addressDto.AddressLine1.Trim(),
                City = addressDto.City.Trim(),
                State = addressDto.State.Trim(),
                Landmark = addressDto.Landmark?.Trim(),
                AlternatePhone = addressDto.AlternatePhone?.Trim(),
                LocationTypeTag = CustomerAddressMappingExtensions.NormalizeAddressType(addressDto.LocationTypeTag),
                IsDefault = addressDto.IsDefault || !hasExistingAddress,
                CreatedAt = now,
                UpdatedAt = now
            };

            dbContext.CustomerAddresses.Add(address);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new GenericResponse<CustomerAddressDto>
            {
                Success = true,
                Message = "Address saved successfully.",
                Content = address.ToDto()
            };
        }
    }
}
