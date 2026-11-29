using FluentValidation.TestHelper;
using Kursora.Identity.Application.Dtos.UserDtos;
using Kursora.Identity.Application.Validators;

namespace Kursora.Identity.Application.Tests.Validators;

public class UpdateProfileRequestValidatorTests
{
    private readonly UpdateProfileRequestValidator _sut = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_ShouldHaveError_WhenFullNameIsEmpty(string fullName)
    {
        // Arrange
        var request = new UpdateProfileRequest { FullName = fullName };

        // Act
        var validation = _sut.TestValidate(request);

        // Assert
        validation.ShouldHaveValidationErrorFor(profileRequest => profileRequest.FullName);
    }

    [Fact]
    public void Validate_ShouldHaveError_WhenFullNameExceedsMaximumLength()
    {
        // Arrange
        var request = new UpdateProfileRequest { FullName = new string('a', 201) };

        // Act
        var validation = _sut.TestValidate(request);

        // Assert
        validation.ShouldHaveValidationErrorFor(profileRequest => profileRequest.FullName);
    }

    [Fact]
    public void Validate_ShouldNotHaveError_WhenFullNameIsValid()
    {
        // Arrange
        var request = new UpdateProfileRequest { FullName = "Updated Name" };

        // Act
        var validation = _sut.TestValidate(request);

        // Assert
        validation.ShouldNotHaveAnyValidationErrors();
    }
}
