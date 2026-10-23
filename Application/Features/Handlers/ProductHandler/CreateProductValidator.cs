using Application.Features.Products.Commands;
using FluentValidation;

namespace Application.Features.Handlers.ProductHandler
{
    public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
    {
        public CreateProductCommandValidator()
        {
            RuleFor(x => x.Product)
                .NotNull().WithMessage("Product data cannot be null.");

            RuleFor(x => x.Product.Name)
                .NotEmpty().WithMessage("Name is required.")
                .MaximumLength(100).WithMessage("Name must not exceed 100 characters.");

            RuleFor(x => x.Product.CategoryId)
                .GreaterThan(0).WithMessage("Valid Category ID is required.");

            RuleFor(x => x.Product.BrandId)
                .GreaterThan(0).WithMessage("Valid Brand ID is required.");

            RuleFor(x => x.Product.Description)
                .NotEmpty().WithMessage("Description is required.")
                .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");

            RuleFor(x => x.Product.SKU)
                .NotEmpty().WithMessage("SKU is required.")
                .MaximumLength(50).WithMessage("SKU must not exceed 50 characters.");
        }
    }

    public class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
    {
        public UpdateProductCommandValidator()
        {
            RuleFor(x => x.Product)
                .NotNull().WithMessage("Product data cannot be null.");

            RuleFor(x => x.Product.ProductId)
                .GreaterThan(0).WithMessage("Valid ProductId is required.");

            RuleFor(x => x.Product.Name)
                .NotEmpty().WithMessage("Name is required.")
                .MaximumLength(100).WithMessage("Name must not exceed 100 characters.");
        }
    }
}
