using FluentValidation;
using Kursora.Catalog.Application.Dtos.LessonDtos;

namespace Kursora.Catalog.Application.Validators;

public class UpdateLessonRequestValidator : AbstractValidator<UpdateLessonRequest>
{
    public UpdateLessonRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters.");

        RuleFor(request => request.DurationMinutes)
            .InclusiveBetween(0, 600).WithMessage("Duration must be between 0 and 600 minutes.");

        RuleFor(request => request.Order)
            .GreaterThanOrEqualTo(0).WithMessage("Order must be zero or greater.");

        RuleFor(request => request.VideoUrl)
            .MaximumLength(500).WithMessage("Video URL must not exceed 500 characters.")
            .When(request => request.VideoUrl is not null);
    }
}
