using Application.Features.Brands.Commands;
using FluentValidation;

namespace Application.Features.Handlers.BrandHandler
{
    public class CreateBrandCommandValidator : AbstractValidator<CreateBrandCommand>
    {
        public CreateBrandCommandValidator()
        {
            RuleFor(x => x.Brand)
                .NotNull().WithMessage("Brand data cannot be null.");

            RuleFor(x => x.Brand.Name)
                .NotEmpty().WithMessage("Brand name is required.")
                .MaximumLength(100).WithMessage("Brand name must not exceed 100 characters.");
        }
    }

    public class UpdateBrandCommandValidator : AbstractValidator<UpdateBrandCommand>
    {
        public UpdateBrandCommandValidator()
        {
            RuleFor(x => x.Brand)
                .NotNull().WithMessage("Brand data cannot be null.");

            RuleFor(x => x.Brand.BrandId)
                .GreaterThan(0).WithMessage("Valid BrandId is required.");

            RuleFor(x => x.Brand.Name)
                .NotEmpty().WithMessage("Brand name is required.")
                .MaximumLength(100).WithMessage("Brand name must not exceed 100 characters.");
        }
    }
}
