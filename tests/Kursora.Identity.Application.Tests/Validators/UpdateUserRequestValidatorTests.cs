using FluentValidation.TestHelper;
using Kursora.Core.Constants;
using Kursora.Identity.Application.Dtos.UserDtos;
using Kursora.Identity.Application.Validators;

namespace Kursora.Identity.Application.Tests.Validators;

public class UpdateUserRequestValidatorTests
{
    private readonly UpdateUserRequestValidator _sut = new();

    [Fact]
    public void Validate_ShouldHaveError_WhenFullNameIsEmpty()
    {
        // Arrange
        var request = new UpdateUserRequest { FullName = string.Empty, Role = RoleConstants.Student };

        // Act
        var validation = _sut.TestValidate(request);

        // Assert
        validation.ShouldHaveValidationErrorFor(userRequest => userRequest.FullName);
    }

    [Fact]
    public void Validate_ShouldHaveError_WhenFullNameExceedsMaximumLength()
    {
        // Arrange
        var request = new UpdateUserRequest { FullName = new string('a', 201), Role = RoleConstants.Student };

        // Act
        var validation = _sut.TestValidate(request);

        // Assert
        validation.ShouldHaveValidationErrorFor(userRequest => userRequest.FullName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Superuser")]
    public void Validate_ShouldHaveError_WhenRoleIsEmptyOrUnknown(string role)
    {
        // Arrange
        var request = new UpdateUserRequest { FullName = "Updated Name", Role = role };

        // Act
        var validation = _sut.TestValidate(request);

        // Assert
        validation.ShouldHaveValidationErrorFor(userRequest => userRequest.Role);
    }

    [Theory]
    [InlineData(RoleConstants.Student)]
    [InlineData(RoleConstants.Instructor)]
    [InlineData(RoleConstants.Admin)]
    public void Validate_ShouldNotHaveError_WhenRequestIsValid(string role)
    {
        // Arrange
        var request = new UpdateUserRequest { FullName = "Updated Name", Role = role };

        // Act
        var validation = _sut.TestValidate(request);

        // Assert
        validation.ShouldNotHaveAnyValidationErrors();
    }
}
