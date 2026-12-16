using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Commands
{
    public record UpdateCustomerAddressCommand(int AddressId, int CustomerId, CustomerAddressDto AddressDto) 
        : IRequest<GenericResponse<CustomerAddressDto>>;
}
