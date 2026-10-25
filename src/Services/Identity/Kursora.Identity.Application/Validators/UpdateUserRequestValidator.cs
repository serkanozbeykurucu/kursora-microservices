using FluentValidation;
using Kursora.Core.Constants;
using Kursora.Identity.Application.Dtos.UserDtos;

namespace Kursora.Identity.Application.Validators;

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(request => request.FullName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Role)
            .NotEmpty()
            .Must(role => role == RoleConstants.Student || role == RoleConstants.Instructor || role == RoleConstants.Admin)
            .WithMessage("Role must be Student, Instructor, or Admin.");
    }
}
