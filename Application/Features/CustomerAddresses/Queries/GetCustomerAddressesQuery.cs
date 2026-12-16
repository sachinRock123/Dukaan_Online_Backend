using MediatR;
using System.Collections.Generic;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Queries
{
    public record GetCustomerAddressesQuery(int CustomerId) 
        : IRequest<GenericResponse<List<CustomerAddressDto>>>;
}
