using FluentValidation;
using Kursora.Ordering.Application.Dtos.CartDtos;

namespace Kursora.Ordering.Application.Validators;

public class AddCartItemRequestValidator : AbstractValidator<AddCartItemRequest>
{
    public AddCartItemRequestValidator()
    {
        RuleFor(request => request.CourseId)
            .NotEmpty()
            .WithMessage("Course id is required.");
    }
}
