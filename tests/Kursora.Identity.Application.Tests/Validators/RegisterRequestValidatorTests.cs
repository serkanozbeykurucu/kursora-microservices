using FluentAssertions;
using Kursora.Identity.Application.Dtos.AuthDtos;
using Kursora.Identity.Application.Validators;
using Kursora.Identity.Domain.Enums;

namespace Kursora.Identity.Application.Tests.Validators;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _sut = new();

    [Fact]
    public async Task Validate_ShouldFail_WhenRoleIsOutsideRegisterableValues()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "new.user@kursora.dev",
            Password = "Passw0rd!",
            FullName = "New User",
            Role = (RegisterableRole)99
        };

        // Act
        var validation = await _sut.ValidateAsync(request);

        // Assert
        validation.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_ShouldPass_WhenStudentRegistrationIsValid()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "new.student@kursora.dev",
            Password = "Passw0rd!",
            FullName = "New Student",
            Role = RegisterableRole.Student
        };

        // Act
        var validation = await _sut.ValidateAsync(request);

        // Assert
        validation.IsValid.Should().BeTrue();
    }
}
