using FluentValidation;
using Kursora.Identity.Application.Dtos.AuthDtos;

namespace Kursora.Identity.Application.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(256);

        RuleFor(request => request.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches(@"\d")
            .WithMessage("Password must contain at least one digit.");

        RuleFor(request => request.FullName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Role)
            .IsInEnum();
    }
}
