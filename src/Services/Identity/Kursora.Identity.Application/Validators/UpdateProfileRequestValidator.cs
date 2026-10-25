using FluentValidation;
using Kursora.Identity.Application.Dtos.UserDtos;

namespace Kursora.Identity.Application.Validators;

public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(request => request.FullName)
            .NotEmpty()
            .MaximumLength(200);
    }
}
