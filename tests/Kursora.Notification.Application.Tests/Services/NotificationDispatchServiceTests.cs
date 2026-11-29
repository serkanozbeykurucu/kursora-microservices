using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Notification.Application.Interfaces.Infrastructure;
using Kursora.Notification.Application.Interfaces.Repositories;
using Kursora.Notification.Application.Services;
using Kursora.Notification.Domain.Enums;
using Microsoft.Extensions.Logging;
using Moq;
using NotificationEntity = Kursora.Notification.Domain.Entities.Notification;

namespace Kursora.Notification.Application.Tests.Services;

public class NotificationDispatchServiceTests
{
    private readonly Mock<INotificationRepository> _notificationRepository = new();
    private readonly Mock<IEmailSender> _emailSender = new();
    private readonly Mock<ILogger<NotificationDispatchService>> _logger = new();
    private readonly NotificationDispatchService _sut;

    public NotificationDispatchServiceTests()
    {
        _emailSender
            .Setup(sender => sender.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _notificationRepository
            .Setup(repository => repository.AddAsync(It.IsAny<NotificationEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationEntity entity, CancellationToken _) => entity);

        _sut = new NotificationDispatchService(
            _notificationRepository.Object,
            _emailSender.Object,
            _logger.Object);
    }

    [Fact]
    public async Task DispatchUserRegisteredAsync_ShouldSkip_WhenSourceEventAlreadyProcessed()
    {
        // Arrange
        var message = new UserRegistered(Guid.CreateVersion7(), "a@kursora.dev", "Ada", "Student");
        _notificationRepository
            .Setup(repository => repository.GetBySourceEventIdAsync(message.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NotificationEntity { SourceEventId = message.Id });

        // Act
        var serviceResponse = await _sut.DispatchUserRegisteredAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _emailSender.Verify(
            sender => sender.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DispatchUserRegisteredAsync_ShouldPersistWelcomeNotification_WhenEmailSucceeds()
    {
        // Arrange
        var message = new UserRegistered(Guid.CreateVersion7(), "a@kursora.dev", "Ada", "Student");
        _notificationRepository
            .Setup(repository => repository.GetBySourceEventIdAsync(message.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationEntity?)null);

        // Act
        var serviceResponse = await _sut.DispatchUserRegisteredAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _notificationRepository.Verify(
            repository => repository.AddAsync(
                It.Is<NotificationEntity>(notification =>
                    notification.Type == NotificationType.Welcome
                    && notification.SourceEventId == message.Id
                    && notification.UserId == message.UserId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchUserRegisteredAsync_ShouldReturnServiceUnavailable_WhenEmailFails()
    {
        // Arrange
        var message = new UserRegistered(Guid.CreateVersion7(), "a@kursora.dev", "Ada", "Student");
        _notificationRepository
            .Setup(repository => repository.GetBySourceEventIdAsync(message.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationEntity?)null);
        _emailSender
            .Setup(sender => sender.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP down"));

        // Act
        var serviceResponse = await _sut.DispatchUserRegisteredAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.ServiceUnavailable);
        _notificationRepository.Verify(
            repository => repository.AddAsync(It.IsAny<NotificationEntity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DispatchOrderCompletedAsync_ShouldPersistNotification_WhenEmailSucceeds()
    {
        // Arrange
        var message = new OrderCompleted(
            Guid.CreateVersion7(),
            "KRS-2026-000001",
            Guid.CreateVersion7(),
            "student@kursora.dev",
            "Student",
            new List<OrderCompletedItem>
            {
                new(Guid.CreateVersion7(), "C# Basics", 99m, Guid.CreateVersion7())
            },
            99m);

        _notificationRepository
            .Setup(repository => repository.GetBySourceEventIdAsync(message.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationEntity?)null);

        // Act
        var serviceResponse = await _sut.DispatchOrderCompletedAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _notificationRepository.Verify(
            repository => repository.AddAsync(
                It.Is<NotificationEntity>(notification =>
                    notification.Type == NotificationType.OrderConfirmed
                    && notification.SourceEventId == message.Id
                    && notification.UserId == message.UserId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchOrderPaymentFailedAsync_ShouldPersistNotification_WhenEmailSucceeds()
    {
        // Arrange
        var message = new OrderPaymentFailed(
            Guid.CreateVersion7(),
            "KRS-2026-000002",
            Guid.CreateVersion7(),
            "student@kursora.dev",
            "Card was declined.");

        _notificationRepository
            .Setup(repository => repository.GetBySourceEventIdAsync(message.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationEntity?)null);

        // Act
        var serviceResponse = await _sut.DispatchOrderPaymentFailedAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _notificationRepository.Verify(
            repository => repository.AddAsync(
                It.Is<NotificationEntity>(notification => notification.Type == NotificationType.PaymentFailed),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DispatchCoursePublishedAsync_ShouldPersistNotification_WhenEmailSucceeds()
    {
        // Arrange
        var message = new CoursePublished(
            Guid.CreateVersion7(),
            "New Course",
            Guid.CreateVersion7(),
            "Instructor",
            "instructor@kursora.dev",
            49m);

        _notificationRepository
            .Setup(repository => repository.GetBySourceEventIdAsync(message.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationEntity?)null);

        // Act
        var serviceResponse = await _sut.DispatchCoursePublishedAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _notificationRepository.Verify(
            repository => repository.AddAsync(
                It.Is<NotificationEntity>(notification =>
                    notification.Type == NotificationType.CoursePublished
                    && notification.UserId == message.InstructorId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
