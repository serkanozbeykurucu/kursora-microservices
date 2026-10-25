using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Kursora.Identity.Infrastructure.Persistence.Seed;

namespace Kursora.Identity.Api.Tests;

public class AuthSessionTests : IdentityApiFixture
{
    public AuthSessionTests(IdentityWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Refresh_ShouldBeRejected_AfterLogout()
    {
        // Arrange
        var loginResponse = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "student1@kursora.dev",
            password = IdentitySeedConstants.SeedPassword
        });
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var accessToken = loginPayload.GetProperty("accessToken").GetString();
        var refreshToken = loginPayload.GetProperty("refreshToken").GetString();
        accessToken.Should().NotBeNullOrWhiteSpace();
        refreshToken.Should().NotBeNullOrWhiteSpace();

        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logoutRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var logoutResponse = await Client.SendAsync(logoutRequest);
        logoutResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        var refreshResponse = await Client.PostAsJsonAsync("/api/v1/auth/refresh", new
        {
            refreshToken
        });

        // Assert
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_ShouldReturnForbidden_WhenCallerIsStudent()
    {
        // Arrange
        var loginResponse = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "student1@kursora.dev",
            password = IdentitySeedConstants.SeedPassword
        });
        loginResponse.EnsureSuccessStatusCode();
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var accessToken = loginPayload.GetProperty("accessToken").GetString();

        using var usersRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users");
        usersRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Act
        var usersResponse = await Client.SendAsync(usersRequest);

        // Assert
        usersResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
