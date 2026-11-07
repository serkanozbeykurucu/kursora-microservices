using FluentValidation;
using Kursora.Review.Application.Dtos.ReviewDtos;

namespace Kursora.Review.Application.Validators;

public class ReviewSearchRequestValidator : AbstractValidator<ReviewSearchRequest>
{
    public ReviewSearchRequestValidator()
    {
        RuleFor(request => request.CourseId)
            .NotEmpty()
            .WithMessage("Course id is required.");

        RuleFor(request => request.Sort)
            .IsInEnum()
            .WithMessage("Sort value is invalid.");
    }
}
