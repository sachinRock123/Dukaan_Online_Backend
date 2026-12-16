using Application.Features.CustomerAddresses.Mappers;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Queries
{
    public class GetCustomerAddressesQueryHandler(IApplicationDbcontext dbContext)
        : IRequestHandler<GetCustomerAddressesQuery, GenericResponse<List<CustomerAddressDto>>>
    {
        public async Task<GenericResponse<List<CustomerAddressDto>>> Handle(GetCustomerAddressesQuery request, CancellationToken cancellationToken)
        {
            var addresses = await dbContext.CustomerAddresses
                .Where(address => address.CustomerId == request.CustomerId)
                .OrderByDescending(address => address.IsDefault)
                .ThenByDescending(address => address.UpdatedAt)
                .Select(address => address.ToDto())
                .ToListAsync(cancellationToken);

            return new GenericResponse<List<CustomerAddressDto>>
            {
                Success = true,
                Message = "Addresses fetched successfully.",
                Content = addresses
            };
        }
    }
}
