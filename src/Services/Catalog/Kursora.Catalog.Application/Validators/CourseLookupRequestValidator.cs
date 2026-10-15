using FluentValidation;
using Kursora.Catalog.Application.Dtos.CourseDtos;

namespace Kursora.Catalog.Application.Validators;

public class CourseLookupRequestValidator : AbstractValidator<CourseLookupRequest>
{
    private const int _maxCourseIds = 50;

    public CourseLookupRequestValidator()
    {
        RuleFor(request => request.CourseIds)
            .NotEmpty().WithMessage("At least one course id is required.")
            .Must(courseIds => courseIds.Count <= _maxCourseIds)
            .WithMessage("A maximum of 50 course ids is allowed.");
    }
}
