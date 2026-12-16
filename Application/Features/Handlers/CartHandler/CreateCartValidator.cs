using Application.Features.CartFeature.Commands;
using FluentValidation;

namespace Application.Features.Handlers.CartHandler
{
    public class AddToCartCommandValidator : AbstractValidator<AddToCartCommand>
    {
        public AddToCartCommandValidator()
        {
            RuleFor(x => x.GetCartDto().ProductId)
                .GreaterThan(0).WithMessage("Valid ProductId is required.");

            RuleFor(x => x.GetCartDto().CustomerId)
                .GreaterThan(0).WithMessage("Valid CustomerId is required.");

            RuleFor(x => x.GetCartDto().Quantity)
                .InclusiveBetween(1, 5).WithMessage("Quantity must be between 1 and 5.");
        }
    }
}
