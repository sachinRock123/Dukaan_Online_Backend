using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Commands
{
    public record CreateCustomerAddressCommand(int CustomerId, CustomerAddressDto AddressDto) 
        : IRequest<GenericResponse<CustomerAddressDto>>;
}
