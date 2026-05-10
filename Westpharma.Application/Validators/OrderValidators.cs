using FluentValidation;
using Westpharma.Application.DTOs;

namespace Westpharma.Application.Validators
{
    public class CreateOrderValidator : AbstractValidator<CreateOrderDto>
    {
        public CreateOrderValidator()
        {
            RuleFor(x => x.Description).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Amount).GreaterThan(0);
        }
    }
}
