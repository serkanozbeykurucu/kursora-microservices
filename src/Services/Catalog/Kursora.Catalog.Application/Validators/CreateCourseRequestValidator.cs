using FluentValidation;
using Kursora.Catalog.Application.Dtos.CourseDtos;

namespace Kursora.Catalog.Application.Validators;

public class CreateCourseRequestValidator : AbstractValidator<CreateCourseRequest>
{
    public CreateCourseRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters.");

        RuleFor(request => request.ShortDescription)
            .NotEmpty().WithMessage("Short description is required.")
            .MaximumLength(500).WithMessage("Short description must not exceed 500 characters.");

        RuleFor(request => request.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(10000).WithMessage("Description must not exceed 10000 characters.");

        RuleFor(request => request.Price)
            .InclusiveBetween(0, 10000).WithMessage("Price must be between 0 and 10000.");

        RuleFor(request => request.CategoryId)
            .NotEmpty().WithMessage("Category is required.");

        RuleFor(request => request.Level)
            .IsInEnum().WithMessage("Level is not valid.");

        RuleFor(request => request.ThumbnailUrl)
            .MaximumLength(500).WithMessage("Thumbnail URL must not exceed 500 characters.")
            .When(request => request.ThumbnailUrl is not null);
    }
}
