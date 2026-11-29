using System.Net;
using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.Review.Application.Dtos.ReviewDtos;

namespace Kursora.Review.Api.Tests;

public class ReviewsIntegrationTests : ReviewApiFixture
{
    public ReviewsIntegrationTests(ReviewWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task GetByCourse_ShouldReturnEmptyPage_WhenCourseHasNoReviews()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();

        // Act
        var reviewsResponse = await Client.GetAsync($"/api/v1/reviews?courseId={courseId}&pageNumber=1&pageSize=10");

        // Assert
        reviewsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await reviewsResponse.Content.ReadFromJsonAsync<Response<PaginatedResponse<ReviewDto>>>();
        body.Should().NotBeNull();
        body!.ResponseCode.Should().Be(ResponseCode.Success);
        body.Data!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByCourse_ShouldReturnBadRequest_WhenCourseIdIsMissing()
    {
        // Arrange
        // Act
        var reviewsResponse = await Client.GetAsync("/api/v1/reviews?pageNumber=1&pageSize=10");

        // Assert
        reviewsResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await reviewsResponse.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task GetMine_ShouldReturnNotFound_WhenAuthenticatedUserHasNoReview()
    {
        // Arrange
        AuthenticateAsStudent(Guid.CreateVersion7());

        // Act
        var mineResponse = await Client.GetAsync($"/api/v1/reviews/mine?courseId={Guid.CreateVersion7()}");

        // Assert
        mineResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await mineResponse.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.ResponseCode.Should().Be(ResponseCode.NotFound);
    }
}
