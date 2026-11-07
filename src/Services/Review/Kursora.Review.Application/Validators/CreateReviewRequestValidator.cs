using FluentValidation;
using Kursora.Review.Application.Dtos.ReviewDtos;

namespace Kursora.Review.Application.Validators;

public class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewRequestValidator()
    {
        RuleFor(request => request.CourseId)
            .NotEmpty()
            .WithMessage("Course id is required.");

        RuleFor(request => request.Rating)
            .InclusiveBetween(1, 5)
            .WithMessage("Rating must be between 1 and 5.");

        RuleFor(request => request.Comment)
            .NotEmpty()
            .WithMessage("Comment is required.")
            .MaximumLength(2000)
            .WithMessage("Comment must be at most 2000 characters.");
    }
}
