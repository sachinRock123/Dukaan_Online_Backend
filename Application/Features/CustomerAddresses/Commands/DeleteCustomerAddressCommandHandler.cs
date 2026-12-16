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
    public class DeleteCustomerAddressCommandHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<DeleteCustomerAddressCommand, GenericResponse<string>>
    {
        public async Task<GenericResponse<string>> Handle(DeleteCustomerAddressCommand command, CancellationToken cancellationToken)
        {
            var addressId = command.AddressId;
            var customerId = command.CustomerId;

            var address = await dbContext.CustomerAddresses
                .FirstOrDefaultAsync(item => item.CustomerAddressId == addressId && item.CustomerId == customerId, cancellationToken);

            if (address == null)
            {
                return new GenericResponse<string>
                {
                    Success = false,
                    Message = "Address was not found."
                };
            }

            var wasDefault = address.IsDefault;
            dbContext.CustomerAddresses.Remove(address);
            await dbContext.SaveChangesAsync(cancellationToken);

            if (wasDefault)
            {
                var nextAddress = await dbContext.CustomerAddresses
                    .Where(item => item.CustomerId == customerId)
                    .OrderByDescending(item => item.UpdatedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                if (nextAddress != null)
                {
                    nextAddress.IsDefault = true;
                    nextAddress.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
            }

            return new GenericResponse<string>
            {
                Success = true,
                Message = "Address deleted successfully."
            };
        }
    }
}
