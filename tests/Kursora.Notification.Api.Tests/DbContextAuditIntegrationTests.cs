using FluentAssertions;
using Kursora.Notification.Domain.Enums;
using Kursora.Notification.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using NotificationEntity = Kursora.Notification.Domain.Entities.Notification;

namespace Kursora.Notification.Api.Tests;

public class DbContextAuditIntegrationTests : NotificationApiFixture
{
    public DbContextAuditIntegrationTests(NotificationWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldAssignGuidV7AndAuditFields_WhenEntityIsAdded()
    {
        // Arrange
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
        var notification = new NotificationEntity
        {
            UserId = Guid.NewGuid(),
            Type = NotificationType.Welcome,
            Title = "Audit title",
            Body = "Audit body",
            SourceEventId = Guid.NewGuid()
        };

        // Act
        await dbContext.Notifications.AddAsync(notification);
        await dbContext.SaveChangesAsync();

        // Assert
        notification.Id.Should().NotBe(Guid.Empty);
        notification.Id.Version.Should().Be(7);
        notification.IsDeleted.Should().BeFalse();
        notification.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(10));
        notification.CreatedBy.Should().NotBeNullOrWhiteSpace();
    }
}
