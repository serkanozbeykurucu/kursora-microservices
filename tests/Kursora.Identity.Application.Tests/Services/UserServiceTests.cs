using System.Security.Claims;
using AutoMapper;
using FluentAssertions;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.EventBus.Messages.Events;
using Kursora.Identity.Application.Dtos.UserDtos;
using Kursora.Identity.Application.Interfaces.Infrastructure;
using Kursora.Identity.Application.Interfaces.Repositories;
using Kursora.Identity.Application.Mappings;
using Kursora.Identity.Application.Services;
using Kursora.Identity.Application.Tests.Support;
using Kursora.Identity.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Identity.Application.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager = IdentityMockFactory.CreateUserManager();
    private readonly Mock<RoleManager<IdentityRole<Guid>>> _roleManager = IdentityMockFactory.CreateRoleManager();
    private readonly Mock<IUserReadRepository> _userReadRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = IdentityMockFactory.CreateUnitOfWorkThatRunsOperations();
    private readonly Mock<IEventPublisher> _eventPublisher = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly Mock<ILogger<UserService>> _logger = new();
    private readonly Guid _currentUserId = Guid.NewGuid();
    private readonly UserService _sut;

    public UserServiceTests()
    {
        var mapper = new MapperConfiguration(configuration => configuration.AddProfile<UserProfile>()).CreateMapper();

        _userUtility.Setup(utility => utility.GetUserId()).Returns(_currentUserId);

        _sut = new UserService(
            _userManager.Object,
            _roleManager.Object,
            _userReadRepository.Object,
            _unitOfWork.Object,
            _eventPublisher.Object,
            mapper,
            _userUtility.Object,
            _logger.Object);
    }

    [Fact]
    public async Task GetMeAsync_ShouldReturnNotFound_WhenCurrentUserDoesNotExist()
    {
        // Arrange
        SetupUserNotFound(_currentUserId);

        // Act
        var response = await _sut.GetMeAsync(CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task GetMeAsync_ShouldReturnSuccessWithRole_WhenCurrentUserExists()
    {
        // Arrange
        var currentUser = CreateUser(_currentUserId);
        SetupUserFound(currentUser);
        SetupRoles(currentUser, RoleConstants.Instructor);

        // Act
        var response = await _sut.GetMeAsync(CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.Success);
        ((Response<UserDto>)response).Data!.Role.Should().Be(RoleConstants.Instructor);
    }

    [Fact]
    public async Task UpdateMeAsync_ShouldReturnBadRequest_WhenFullNameIsEmpty()
    {
        // Arrange
        var request = new UpdateProfileRequest { FullName = string.Empty };

        // Act
        var response = await _sut.UpdateMeAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateMeAsync_ShouldReturnNotFound_WhenCurrentUserDoesNotExist()
    {
        // Arrange
        var request = new UpdateProfileRequest { FullName = "Updated Name" };
        SetupUserNotFound(_currentUserId);

        // Act
        var response = await _sut.UpdateMeAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task UpdateMeAsync_ShouldReturnBadRequest_WhenUserUpdateFails()
    {
        // Arrange
        var request = new UpdateProfileRequest { FullName = "Updated Name" };
        var currentUser = CreateUser(_currentUserId);
        SetupUserFound(currentUser);
        _userManager
            .Setup(manager => manager.UpdateAsync(currentUser))
            .ReturnsAsync(IdentityMockFactory.FailedResult("Update failed."));

        // Act
        var response = await _sut.UpdateMeAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateMeAsync_ShouldReturnSuccessWithNewFullName_WhenRequestIsValid()
    {
        // Arrange
        var request = new UpdateProfileRequest { FullName = "Updated Name" };
        var currentUser = CreateUser(_currentUserId);
        SetupUserFound(currentUser);
        SetupSuccessfulUpdate(currentUser);
        SetupRoles(currentUser, RoleConstants.Student);

        // Act
        var response = await _sut.UpdateMeAsync(request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.Success);
        ((Response<UserDto>)response).Data!.FullName.Should().Be("Updated Name");
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var missingUserId = Guid.NewGuid();
        SetupUserNotFound(missingUserId);

        // Act
        var response = await _sut.GetByIdAsync(missingUserId, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnSuccess_WhenUserExists()
    {
        // Arrange
        var existingUser = CreateUser(Guid.NewGuid());
        SetupUserFound(existingUser);
        SetupRoles(existingUser, RoleConstants.Student);

        // Act
        var response = await _sut.GetByIdAsync(existingUser.Id, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.Success);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnBadRequest_WhenRequestIsInvalid()
    {
        // Arrange
        var request = new UpdateUserRequest { FullName = string.Empty, Role = "Superuser" };

        // Act
        var response = await _sut.UpdateAsync(Guid.NewGuid(), request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var missingUserId = Guid.NewGuid();
        var request = new UpdateUserRequest { FullName = "Updated Name", Role = RoleConstants.Instructor };
        SetupUserNotFound(missingUserId);

        // Act
        var response = await _sut.UpdateAsync(missingUserId, request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnBadRequest_WhenRoleDoesNotExist()
    {
        // Arrange
        var userToUpdate = CreateUser(Guid.NewGuid());
        var request = new UpdateUserRequest { FullName = "Updated Name", Role = RoleConstants.Instructor };
        SetupUserFound(userToUpdate);
        _roleManager
            .Setup(manager => manager.RoleExistsAsync(RoleConstants.Instructor))
            .ReturnsAsync(false);

        // Act
        var response = await _sut.UpdateAsync(userToUpdate.Id, request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnBadRequest_WhenAddToRoleFails()
    {
        // Arrange
        var userToUpdate = CreateUser(Guid.NewGuid());
        var request = new UpdateUserRequest { FullName = "Updated Name", Role = RoleConstants.Instructor };
        SetupUserFound(userToUpdate);
        SetupSuccessfulUpdate(userToUpdate);
        SetupRoleExists(RoleConstants.Instructor);
        _userManager
            .Setup(manager => manager.GetRolesAsync(userToUpdate))
            .ReturnsAsync([RoleConstants.Student]);
        _userManager
            .Setup(manager => manager.RemoveFromRolesAsync(userToUpdate, It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManager
            .Setup(manager => manager.AddToRoleAsync(userToUpdate, RoleConstants.Instructor))
            .ReturnsAsync(IdentityMockFactory.FailedResult("Role assignment failed."));

        // Act
        var response = await _sut.UpdateAsync(userToUpdate.Id, request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnSuccessWithNewRole_WhenRequestIsValid()
    {
        // Arrange
        var userToUpdate = CreateUser(Guid.NewGuid());
        var request = new UpdateUserRequest { FullName = "Updated Name", Role = RoleConstants.Instructor };
        SetupUserFound(userToUpdate);
        SetupSuccessfulUpdate(userToUpdate);
        SetupRoleExists(RoleConstants.Instructor);
        _userManager
            .SetupSequence(manager => manager.GetRolesAsync(userToUpdate))
            .ReturnsAsync([RoleConstants.Student])
            .ReturnsAsync([RoleConstants.Instructor]);
        _userManager
            .Setup(manager => manager.RemoveFromRolesAsync(userToUpdate, It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManager
            .Setup(manager => manager.AddToRoleAsync(userToUpdate, RoleConstants.Instructor))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var response = await _sut.UpdateAsync(userToUpdate.Id, request, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.Success);
        ((Response<UserDto>)response).Data!.Role.Should().Be(RoleConstants.Instructor);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var missingUserId = Guid.NewGuid();
        SetupUserNotFound(missingUserId);

        // Act
        var response = await _sut.DeleteAsync(missingUserId, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnBadRequest_WhenUserUpdateFails()
    {
        // Arrange
        var userToDelete = CreateUser(Guid.NewGuid());
        SetupUserFound(userToDelete);
        _userManager
            .Setup(manager => manager.UpdateAsync(userToDelete))
            .ReturnsAsync(IdentityMockFactory.FailedResult("Update failed."));

        // Act
        var response = await _sut.DeleteAsync(userToDelete.Id, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task DeleteAsync_ShouldNotPublishUserDeleted_WhenSecurityStampUpdateFails()
    {
        // Arrange
        var userToDelete = CreateUser(Guid.NewGuid());
        SetupUserFound(userToDelete);
        _userManager
            .Setup(manager => manager.UpdateAsync(userToDelete))
            .ReturnsAsync(IdentityResult.Success);
        _userManager
            .Setup(manager => manager.UpdateSecurityStampAsync(userToDelete))
            .ReturnsAsync(IdentityMockFactory.FailedResult("Stamp failed."));

        // Act
        await _sut.DeleteAsync(userToDelete.Id, CancellationToken.None);

        // Assert
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.IsAny<UserDeleted>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNoContentAndPublishUserDeleted_WhenUserExists()
    {
        // Arrange
        var userToDelete = CreateUser(Guid.NewGuid());
        SetupUserFound(userToDelete);
        _userManager
            .Setup(manager => manager.UpdateAsync(userToDelete))
            .ReturnsAsync(IdentityResult.Success);
        _userManager
            .Setup(manager => manager.UpdateSecurityStampAsync(userToDelete))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var response = await _sut.DeleteAsync(userToDelete.Id, CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.NoContent);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.Is<UserDeleted>(deleted => deleted.UserId == userToDelete.Id), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private void SetupUserFound(ApplicationUser user)
    {
        _userManager
            .Setup(manager => manager.FindByIdAsync(user.Id.ToString()))
            .ReturnsAsync(user);
    }

    private void SetupUserNotFound(Guid userId)
    {
        _userManager
            .Setup(manager => manager.FindByIdAsync(userId.ToString()))
            .ReturnsAsync((ApplicationUser?)null);
    }

    private void SetupRoles(ApplicationUser user, string roleName)
    {
        _userManager
            .Setup(manager => manager.GetRolesAsync(user))
            .ReturnsAsync([roleName]);
    }

    private void SetupRoleExists(string roleName)
    {
        _roleManager
            .Setup(manager => manager.RoleExistsAsync(roleName))
            .ReturnsAsync(true);
    }

    private void SetupSuccessfulUpdate(ApplicationUser user)
    {
        _userManager
            .Setup(manager => manager.UpdateAsync(user))
            .ReturnsAsync(IdentityResult.Success);
        _userManager
            .Setup(manager => manager.GetClaimsAsync(user))
            .ReturnsAsync([]);
        _userManager
            .Setup(manager => manager.AddClaimAsync(user, It.IsAny<Claim>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManager
            .Setup(manager => manager.UpdateSecurityStampAsync(user))
            .ReturnsAsync(IdentityResult.Success);
    }

    private static ApplicationUser CreateUser(Guid userId)
    {
        return new ApplicationUser
        {
            Id = userId,
            Email = "existing.user@kursora.dev",
            UserName = "existing.user@kursora.dev",
            FullName = "Existing User"
        };
    }
}
