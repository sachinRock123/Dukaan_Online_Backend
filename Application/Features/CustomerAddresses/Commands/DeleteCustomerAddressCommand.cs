using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Commands
{
    public record DeleteCustomerAddressCommand(int AddressId, int CustomerId) 
        : IRequest<GenericResponse<string>>;
}
