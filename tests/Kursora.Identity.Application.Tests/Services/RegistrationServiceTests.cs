using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Identity.Application.Dtos.AuthDtos;
using Kursora.Identity.Application.Interfaces.Infrastructure;
using Kursora.Identity.Application.Interfaces.Repositories;
using Kursora.Identity.Application.Mappings;
using Kursora.Identity.Application.Services;
using Kursora.Identity.Application.Tests.Support;
using Kursora.Identity.Domain.Entities;
using Kursora.Identity.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Identity.Application.Tests.Services;

public class RegistrationServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager = IdentityMockFactory.CreateUserManager();
    private readonly Mock<RoleManager<IdentityRole<Guid>>> _roleManager = IdentityMockFactory.CreateRoleManager();
    private readonly Mock<IUnitOfWork> _unitOfWork = IdentityMockFactory.CreateUnitOfWorkThatRunsOperations();
    private readonly Mock<IEventPublisher> _eventPublisher = new();
    private readonly Mock<IValidator<RegisterRequest>> _registerValidator = new();
    private readonly Mock<ILogger<RegistrationService>> _logger = new();
    private readonly RegistrationService _sut;

    public RegistrationServiceTests()
    {
        var mapper = new MapperConfiguration(configuration => configuration.AddProfile<UserProfile>()).CreateMapper();

        _registerValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<RegisterRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _roleManager
            .Setup(manager => manager.RoleExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(true);

        _sut = new RegistrationService(
            _userManager.Object,
            _roleManager.Object,
            _unitOfWork.Object,
            _eventPublisher.Object,
            _registerValidator.Object,
            mapper,
            _logger.Object);
    }

    [Fact]
    public async Task RegisterAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        var request = CreateRequest();
        _registerValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult([new ValidationFailure(nameof(RegisterRequest.Email), "Email is invalid.")]));

        // Act
        var response = await _sut.RegisterAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task RegisterAsync_ShouldReturnBadRequest_WhenRoleDoesNotExist()
    {
        // Arrange
        var request = CreateRequest();
        _roleManager
            .Setup(manager => manager.RoleExistsAsync(request.Role.ToString()))
            .ReturnsAsync(false);

        // Act
        var response = await _sut.RegisterAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task RegisterAsync_ShouldReturnBadRequest_WhenCreateUserFails()
    {
        // Arrange
        var request = CreateRequest();
        _userManager
            .Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityMockFactory.FailedResult("Email already taken."));

        // Act
        var response = await _sut.RegisterAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task RegisterAsync_ShouldReturnBadRequest_WhenAddToRoleFails()
    {
        // Arrange
        var request = CreateRequest();
        SetupCreateUserSucceeds(request);
        _userManager
            .Setup(manager => manager.AddToRoleAsync(It.IsAny<ApplicationUser>(), request.Role.ToString()))
            .ReturnsAsync(IdentityMockFactory.FailedResult("Role assignment failed."));

        // Act
        var response = await _sut.RegisterAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task RegisterAsync_ShouldReturnBadRequest_WhenAddClaimFails()
    {
        // Arrange
        var request = CreateRequest();
        SetupCreateUserSucceeds(request);
        SetupAddToRoleSucceeds(request);
        _userManager
            .Setup(manager => manager.AddClaimAsync(It.IsAny<ApplicationUser>(), It.IsAny<System.Security.Claims.Claim>()))
            .ReturnsAsync(IdentityMockFactory.FailedResult("Claim failed."));

        // Act
        var response = await _sut.RegisterAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task RegisterAsync_ShouldNotPublishUserRegistered_WhenCreateUserFails()
    {
        // Arrange
        var request = CreateRequest();
        _userManager
            .Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityMockFactory.FailedResult("Email already taken."));

        // Act
        await _sut.RegisterAsync(request, CancellationToken.None);

        // Assert
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.IsAny<UserRegistered>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_ShouldReturnCreatedAndPublishUserRegistered_WhenRequestIsValid()
    {
        // Arrange
        var request = CreateRequest();
        SetupCreateUserSucceeds(request);
        SetupAddToRoleSucceeds(request);
        _userManager
            .Setup(manager => manager.AddClaimAsync(It.IsAny<ApplicationUser>(), It.IsAny<System.Security.Claims.Claim>()))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var response = await _sut.RegisterAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.Created);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(
                It.Is<UserRegistered>(registered => registered.Email == request.Email && registered.Role == request.Role.ToString()),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private void SetupCreateUserSucceeds(RegisterRequest request)
    {
        _userManager
            .Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityResult.Success);
    }

    private void SetupAddToRoleSucceeds(RegisterRequest request)
    {
        _userManager
            .Setup(manager => manager.AddToRoleAsync(It.IsAny<ApplicationUser>(), request.Role.ToString()))
            .ReturnsAsync(IdentityResult.Success);
    }

    private static RegisterRequest CreateRequest()
    {
        return new RegisterRequest
        {
            Email = "new.student@kursora.dev",
            Password = "Passw0rd!",
            FullName = "New Student",
            Role = RegisterableRole.Student
        };
    }
}
