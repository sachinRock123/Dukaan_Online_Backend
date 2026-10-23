using Application.Features.CustomerAddresses.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Commands
{
    public class UpdateCustomerAddressCommandHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<UpdateCustomerAddressCommand, GenericResponse<CustomerAddressDto>>
    {
        public async Task<GenericResponse<CustomerAddressDto>> Handle(UpdateCustomerAddressCommand command, CancellationToken cancellationToken)
        {
            var addressId = command.AddressId;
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

            var address = await dbContext.CustomerAddresses
                .FirstOrDefaultAsync(item => item.CustomerAddressId == addressId && item.CustomerId == customerId, cancellationToken);

            if (address == null)
            {
                return new GenericResponse<CustomerAddressDto>
                {
                    Success = false,
                    Message = "Address was not found."
                };
            }

            if (addressDto.IsDefault)
            {
                var existingDefaults = await dbContext.CustomerAddresses
                    .Where(a => a.CustomerId == customerId && a.IsDefault)
                    .ToListAsync(cancellationToken);

                foreach (var def in existingDefaults)
                {
                    def.IsDefault = false;
                }
            }

            address.FullName = addressDto.FullName.Trim();
            address.Phone = addressDto.Phone.Trim();
            address.Pincode = addressDto.Pincode.Trim();
            address.Locality = addressDto.Locality.Trim();
            address.AddressLine1 = addressDto.AddressLine1.Trim();
            address.City = addressDto.City.Trim();
            address.State = addressDto.State.Trim();
            address.Landmark = addressDto.Landmark?.Trim();
            address.AlternatePhone = addressDto.AlternatePhone?.Trim();
            address.LocationTypeTag = CustomerAddressMappingExtensions.NormalizeAddressType(addressDto.LocationTypeTag);
            address.IsDefault = addressDto.IsDefault || address.IsDefault;
            address.UpdatedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            return new GenericResponse<CustomerAddressDto>
            {
                Success = true,
                Message = "Address updated successfully.",
                Content = address.ToDto()
            };
        }
    }
}
