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
    public class SetDefaultAddressCommandHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<SetDefaultAddressCommand, GenericResponse<CustomerAddressDto>>
    {
        public async Task<GenericResponse<CustomerAddressDto>> Handle(SetDefaultAddressCommand command, CancellationToken cancellationToken)
        {
            var addressId = command.AddressId;
            var customerId = command.CustomerId;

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

            var existingDefaults = await dbContext.CustomerAddresses
                .Where(a => a.CustomerId == customerId && a.IsDefault)
                .ToListAsync(cancellationToken);

            foreach (var def in existingDefaults)
            {
                def.IsDefault = false;
            }

            address.IsDefault = true;
            address.UpdatedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            return new GenericResponse<CustomerAddressDto>
            {
                Success = true,
                Message = "Default address updated successfully.",
                Content = address.ToDto()
            };
        }
    }
}
