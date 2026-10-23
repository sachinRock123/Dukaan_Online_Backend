using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Commands
{
    public record SetDefaultAddressCommand(int AddressId, int CustomerId) 
        : IRequest<GenericResponse<CustomerAddressDto>>;
}
