using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Identity.Application.Services;
using Kursora.Identity.Application.Tests.Support;
using Kursora.Identity.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Identity.Application.Tests.Services;

public class SessionServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager = IdentityMockFactory.CreateUserManager();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly Mock<ILogger<SessionService>> _logger = new();
    private readonly Guid _currentUserId = Guid.NewGuid();
    private readonly SessionService _sut;

    public SessionServiceTests()
    {
        _userUtility.Setup(utility => utility.GetUserId()).Returns(_currentUserId);

        _sut = new SessionService(_userManager.Object, _userUtility.Object, _logger.Object);
    }

    [Fact]
    public async Task LogoutAsync_ShouldReturnNotFound_WhenCurrentUserDoesNotExist()
    {
        // Arrange
        _userManager
            .Setup(manager => manager.FindByIdAsync(_currentUserId.ToString()))
            .ReturnsAsync((ApplicationUser?)null);

        // Act
        var response = await _sut.LogoutAsync(CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task LogoutAsync_ShouldReturnBadRequest_WhenSecurityStampUpdateFails()
    {
        // Arrange
        var currentUser = new ApplicationUser { Id = _currentUserId };
        _userManager
            .Setup(manager => manager.FindByIdAsync(_currentUserId.ToString()))
            .ReturnsAsync(currentUser);
        _userManager
            .Setup(manager => manager.UpdateSecurityStampAsync(currentUser))
            .ReturnsAsync(IdentityMockFactory.FailedResult("stamp failed"));

        // Act
        var response = await _sut.LogoutAsync(CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task LogoutAsync_ShouldReturnSuccess_WhenSecurityStampIsUpdated()
    {
        // Arrange
        var currentUser = new ApplicationUser { Id = _currentUserId };
        _userManager
            .Setup(manager => manager.FindByIdAsync(_currentUserId.ToString()))
            .ReturnsAsync(currentUser);
        _userManager
            .Setup(manager => manager.UpdateSecurityStampAsync(currentUser))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var response = await _sut.LogoutAsync(CancellationToken.None);

        // Assert
        response.ResponseCode.Should().Be(ResponseCode.Success);
    }
}
