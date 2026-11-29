using System.Net;
using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.Ordering.Application.Dtos.CartDtos;

namespace Kursora.Ordering.Api.Tests;

public class CartIntegrationTests : OrderingApiFixture
{
    public CartIntegrationTests(OrderingWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Get_ShouldReturnEmptyCart_WhenUserIsAuthenticatedAndHasNoCart()
    {
        // Arrange
        var studentId = Guid.CreateVersion7();
        AuthenticateAsStudent(studentId);

        // Act
        var cartResponse = await Client.GetAsync("/api/v1/cart");

        // Assert
        cartResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await cartResponse.Content.ReadFromJsonAsync<Response<CartDto>>();
        body.Should().NotBeNull();
        body!.ResponseCode.Should().Be(ResponseCode.Success);
        body.Data!.UserId.Should().Be(studentId);
        body.Data.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_ShouldReturnUnauthorized_WhenRequestIsAnonymous()
    {
        // Arrange
        // Act
        var cartResponse = await Client.GetAsync("/api/v1/cart");

        // Assert
        cartResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
