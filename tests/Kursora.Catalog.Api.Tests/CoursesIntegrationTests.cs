using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Kursora.Catalog.Application.Dtos.CategoryDtos;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Dtos.LessonDtos;
using Kursora.Catalog.Application.Dtos.SectionDtos;
using Kursora.Catalog.Domain.Enums;
using Kursora.Core.Responses;
using Kursora.Identity.Infrastructure.Persistence.Seed;

namespace Kursora.Catalog.Api.Tests;

public class CoursesIntegrationTests : CatalogApiFixture
{
    public CoursesIntegrationTests(CatalogWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task CreateSearchPublish_ShouldSucceed_WhenCurriculumIsComplete()
    {
        // Arrange
        await Factory.AuthenticateCatalogAsAsync("admin@kursora.dev", IdentitySeedConstants.SeedPassword);
        var categoryResponse = await Client.PostAsJsonAsync("/api/v1/categories", new CreateCategoryRequest { Name = $"Integration Category {Guid.CreateVersion7():N}" });
        categoryResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdCategory = await categoryResponse.Content.ReadFromJsonAsync<Response<CategoryDto>>();
        createdCategory.Should().NotBeNull();
        createdCategory!.ResponseCode.Should().Be(ResponseCode.Created);
        createdCategory.Data.Should().NotBeNull();

        await Factory.AuthenticateCatalogAsAsync("ayse.instructor@kursora.dev", IdentitySeedConstants.SeedPassword);
        var createCourseResponse = await Client.PostAsJsonAsync("/api/v1/courses",
            new CreateCourseRequest
            {
                Title = $"Integration Course {Guid.CreateVersion7():N}",
                ShortDescription = "Short description for integration test.",
                Description = "Longer description for the integration course used in create/search/publish flow.",
                Price = 99,
                Level = CourseLevel.Beginner,
                CategoryId = createdCategory.Data!.Id
            });

        createCourseResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdCourse = await createCourseResponse.Content.ReadFromJsonAsync<Response<CourseDetailDto>>();
        createdCourse.Should().NotBeNull();
        createdCourse!.ResponseCode.Should().Be(ResponseCode.Created);
        createdCourse.Data.Should().NotBeNull();
        var courseId = createdCourse.Data!.Id;

        var createSectionResponse = await Client.PostAsJsonAsync($"/api/v1/courses/{courseId}/sections", new CreateSectionRequest { Title = "Getting started", Order = 1 });
        createSectionResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdSection = await createSectionResponse.Content.ReadFromJsonAsync<Response<SectionDto>>();
        createdSection.Should().NotBeNull();
        createdSection!.Data.Should().NotBeNull();

        var createLessonResponse = await Client.PostAsJsonAsync($"/api/v1/courses/{courseId}/sections/{createdSection.Data!.Id}/lessons",
            new CreateLessonRequest
            {
                Title = "Hello World",
                DurationMinutes = 12,
                Order = 1,
                IsPreview = true
            });
        createLessonResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        // Act
        var publishResponse = await Client.PostAsync($"/api/v1/courses/{courseId}/publish", content: null);
        Factory.ClearCatalogAuthentication();
        var searchResponse = await Client.GetAsync($"/api/v1/courses?search={Uri.EscapeDataString(createdCourse.Data.Title)}&pageNumber=1&pageSize=20");

        // Assert
        publishResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var publishedCourse = await publishResponse.Content.ReadFromJsonAsync<Response<CourseDetailDto>>();
        publishedCourse.Should().NotBeNull();
        publishedCourse!.ResponseCode.Should().Be(ResponseCode.Success);
        publishedCourse.Data.Should().NotBeNull();
        publishedCourse.Data!.Status.Should().Be(CourseStatus.Published.ToString());

        searchResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var searchResult = await searchResponse.Content.ReadFromJsonAsync<Response<PaginatedResponse<CourseSummaryDto>>>();
        searchResult.Should().NotBeNull();
        searchResult!.ResponseCode.Should().Be(ResponseCode.Success);
        searchResult.Data.Should().NotBeNull();
        searchResult.Data!.Items.Should().Contain(course => course.Id == courseId);
    }

    [Fact]
    public async Task GetById_ShouldReturnNotFound_WhenDraftIsRequestedAnonymously()
    {
        // Arrange
        await Factory.AuthenticateCatalogAsAsync("admin@kursora.dev", IdentitySeedConstants.SeedPassword);
        var categoryResponse = await Client.PostAsJsonAsync(
            "/api/v1/categories",
            new CreateCategoryRequest { Name = $"Draft Category {Guid.CreateVersion7():N}" });
        var createdCategory = await categoryResponse.Content.ReadFromJsonAsync<Response<CategoryDto>>();

        await Factory.AuthenticateCatalogAsAsync("ayse.instructor@kursora.dev", IdentitySeedConstants.SeedPassword);
        var createCourseResponse = await Client.PostAsJsonAsync(
            "/api/v1/courses",
            new CreateCourseRequest
            {
                Title = $"Hidden Draft {Guid.CreateVersion7():N}",
                ShortDescription = "Draft short description.",
                Description = "Draft description that should not be visible anonymously.",
                Price = 49,
                Level = CourseLevel.Beginner,
                CategoryId = createdCategory!.Data!.Id
            });
        var createdCourse = await createCourseResponse.Content.ReadFromJsonAsync<Response<CourseDetailDto>>();

        Factory.ClearCatalogAuthentication();

        // Act
        var getByIdResponse = await Client.GetAsync($"/api/v1/courses/{createdCourse!.Data!.Id}");

        // Assert
        getByIdResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await getByIdResponse.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task GetMine_ShouldSucceed_WhenCatalogAcceptsIdentityToken()
    {
        // Arrange
        await Factory.AuthenticateCatalogAsAsync("ayse.instructor@kursora.dev", IdentitySeedConstants.SeedPassword);

        // Act
        var mineResponse = await Client.GetAsync("/api/v1/courses/mine?pageNumber=1&pageSize=10");

        // Assert
        mineResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await mineResponse.Content.ReadFromJsonAsync<Response<PaginatedResponse<CourseSummaryDto>>>();
        body.Should().NotBeNull();
        body!.ResponseCode.Should().Be(ResponseCode.Success);
    }
}
