using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Notification.Application.Dtos.NotificationDtos;
using Kursora.Notification.Application.Interfaces.Repositories;
using Kursora.Notification.Application.Mappings;
using Kursora.Notification.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using NotificationEntity = Kursora.Notification.Domain.Entities.Notification;

namespace Kursora.Notification.Application.Tests.Services;

public class NotificationServiceTests
{
    private readonly Mock<INotificationRepository> _notificationRepository = new();
    private readonly Mock<ILogger<NotificationService>> _logger = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly NotificationService _sut;
    private readonly Guid _currentUserId = Guid.CreateVersion7();

    public NotificationServiceTests()
    {
        var mapper = new MapperConfiguration(configuration => configuration.AddProfile<NotificationProfile>()).CreateMapper();
        _userUtility.Setup(utility => utility.GetUserId()).Returns(_currentUserId);
        _sut = new NotificationService(_notificationRepository.Object, mapper, _userUtility.Object, _logger.Object);
    }

    [Fact]
    public async Task MarkAsReadAsync_ShouldReturnNotFound_WhenNotificationMissing()
    {
        // Arrange
        SetupNotificationLookup(null);

        // Act
        var serviceResponse = await _sut.MarkAsReadAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task MarkAsReadAsync_ShouldReturnForbidden_WhenNotificationBelongsToAnotherUser()
    {
        // Arrange
        var notificationOfAnotherUser = new NotificationEntity { Id = Guid.CreateVersion7(), UserId = Guid.CreateVersion7() };
        SetupNotificationLookup(notificationOfAnotherUser);

        // Act
        var serviceResponse = await _sut.MarkAsReadAsync(notificationOfAnotherUser.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task MarkAsReadAsync_ShouldSetReadAtAndReturnNoContent_WhenNotificationIsUnread()
    {
        // Arrange
        var unreadNotification = new NotificationEntity { Id = Guid.CreateVersion7(), UserId = _currentUserId };
        SetupNotificationLookup(unreadNotification);

        // Act
        var serviceResponse = await _sut.MarkAsReadAsync(unreadNotification.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        unreadNotification.ReadAt.Should().NotBeNull();
        _notificationRepository.Verify(
            repository => repository.UpdateAsync(unreadNotification, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MarkAsReadAsync_ShouldNotUpdate_WhenNotificationIsAlreadyRead()
    {
        // Arrange
        var alreadyReadNotification = new NotificationEntity
        {
            Id = Guid.CreateVersion7(),
            UserId = _currentUserId,
            ReadAt = DateTime.UtcNow.AddDays(-1)
        };
        SetupNotificationLookup(alreadyReadNotification);

        // Act
        var serviceResponse = await _sut.MarkAsReadAsync(alreadyReadNotification.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        _notificationRepository.Verify(
            repository => repository.UpdateAsync(It.IsAny<NotificationEntity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetUnreadCountAsync_ShouldReturnRepositoryCount_WhenCalled()
    {
        // Arrange
        _notificationRepository
            .Setup(repository => repository.CountAsync(It.IsAny<Expression<Func<NotificationEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        // Act
        var serviceResponse = await _sut.GetUnreadCountAsync(CancellationToken.None);

        // Assert
        var unreadCountResponse = serviceResponse.Should().BeOfType<Response<UnreadCountDto>>().Subject;
        unreadCountResponse.Data!.Count.Should().Be(3);
    }

    private void SetupNotificationLookup(NotificationEntity? notification)
    {
        _notificationRepository
            .Setup(repository => repository.GetAsync(It.IsAny<Expression<Func<NotificationEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(notification);
    }
}
