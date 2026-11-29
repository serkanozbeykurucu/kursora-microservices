using System.Net;
using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.Notification.Application.Dtos.NotificationDtos;

namespace Kursora.Notification.Api.Tests;

public class NotificationsIntegrationTests : NotificationApiFixture
{
    public NotificationsIntegrationTests(NotificationWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task GetUnreadCount_ShouldReturnZero_WhenUserHasNoNotifications()
    {
        // Arrange
        AuthenticateAsStudent(Guid.CreateVersion7());

        // Act
        var unreadCountResponse = await Client.GetAsync("/api/v1/notifications/mine/unread-count");

        // Assert
        unreadCountResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await unreadCountResponse.Content.ReadFromJsonAsync<Response<UnreadCountDto>>();
        body.Should().NotBeNull();
        body!.ResponseCode.Should().Be(ResponseCode.Success);
        body.Data!.Count.Should().Be(0);
    }

    [Fact]
    public async Task GetUnreadCount_ShouldReturnUnauthorized_WhenRequestIsAnonymous()
    {
        // Arrange
        // Act
        var unreadCountResponse = await Client.GetAsync("/api/v1/notifications/mine/unread-count");

        // Assert
        unreadCountResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
