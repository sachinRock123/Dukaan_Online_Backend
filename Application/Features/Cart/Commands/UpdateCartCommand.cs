using Application.DTO;
using MediatR;
using static Application.DTO.Auth;

namespace Application.Features.CartFeature.Commands
{
    public class UpdateCartCommand : IRequest<GenericResponse<CartDto>>
    {
        public CartDto? Entity { get; set; }
        public string? Url { get; set; }

        public int CartId { get; set; }
        public int CustomerId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }

        public CartDto GetCartDto() => Entity ?? new CartDto
        {
            CartId = CartId,
            CustomerId = CustomerId,
            ProductId = ProductId,
            Quantity = Quantity
        };
    }
}
