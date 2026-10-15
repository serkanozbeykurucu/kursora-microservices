using FluentValidation;
using Kursora.Catalog.Application.Dtos.SectionDtos;

namespace Kursora.Catalog.Application.Validators;

public class CreateSectionRequestValidator : AbstractValidator<CreateSectionRequest>
{
    public CreateSectionRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters.");

        RuleFor(request => request.Order)
            .GreaterThanOrEqualTo(0).WithMessage("Order must be zero or greater.");
    }
}
