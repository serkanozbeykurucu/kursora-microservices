using FluentValidation.TestHelper;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Validators;

namespace Kursora.Catalog.Application.Tests.Validators;

public class CourseLookupRequestValidatorTests
{
    private readonly CourseLookupRequestValidator _sut = new();

    [Fact]
    public void Validate_ShouldHaveError_WhenCourseIdsAreEmpty()
    {
        // Arrange
        var request = new CourseLookupRequest();

        // Act
        var validationResult = _sut.TestValidate(request);

        // Assert
        validationResult.ShouldHaveValidationErrorFor(lookupRequest => lookupRequest.CourseIds);
    }

    [Fact]
    public void Validate_ShouldHaveError_WhenMoreThanFiftyCourseIdsAreProvided()
    {
        // Arrange
        var request = new CourseLookupRequest
        {
            CourseIds = Enumerable.Range(0, 51).Select(_ => Guid.CreateVersion7()).ToList()
        };

        // Act
        var validationResult = _sut.TestValidate(request);

        // Assert
        validationResult.ShouldHaveValidationErrorFor(lookupRequest => lookupRequest.CourseIds);
    }

    [Fact]
    public void Validate_ShouldNotHaveError_WhenCourseIdsAreWithinLimit()
    {
        // Arrange
        var request = new CourseLookupRequest
        {
            CourseIds = Enumerable.Range(0, 50).Select(_ => Guid.CreateVersion7()).ToList()
        };

        // Act
        var validationResult = _sut.TestValidate(request);

        // Assert
        validationResult.ShouldNotHaveAnyValidationErrors();
    }
}
