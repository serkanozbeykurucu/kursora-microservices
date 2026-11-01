using FluentValidation;
using Kursora.Ordering.Application.Dtos.CheckoutDtos;

namespace Kursora.Ordering.Application.Validators;

public class CheckoutRequestValidator : AbstractValidator<CheckoutRequest>
{
    public CheckoutRequestValidator()
    {
        RuleFor(request => request.CardNumber)
            .NotEmpty()
            .WithMessage("Card number is required.")
            .Matches(@"^\d{13,19}$")
            .WithMessage("Card number must be 13 to 19 digits.");
    }
}
