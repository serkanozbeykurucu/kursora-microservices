using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.Ordering.Application.Dtos.CatalogDtos;
using Kursora.Ordering.Infrastructure.Clients;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Ordering.Application.Tests.Clients;

public class CatalogClientTests
{
    [Fact]
    public async Task LookupCoursesAsync_ShouldReturnServiceUnavailable_WhenStatusIs503()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://catalog-service") };
        var sut = new CatalogClient(httpClient, Mock.Of<ILogger<CatalogClient>>());

        // Act
        var serviceResponse = await sut.LookupCoursesAsync(new List<Guid> { Guid.CreateVersion7() }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.ServiceUnavailable);
    }

    [Fact]
    public async Task LookupCoursesAsync_ShouldReturnServiceUnavailable_WhenRequestTimesOut()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => throw new HttpRequestException("Connection timed out."));
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://catalog-service") };
        var sut = new CatalogClient(httpClient, Mock.Of<ILogger<CatalogClient>>());

        // Act
        var serviceResponse = await sut.LookupCoursesAsync(new List<Guid> { Guid.CreateVersion7() }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.ServiceUnavailable);
        serviceResponse.Message.Should().Be("Course catalog is temporarily unavailable.");
    }

    [Fact]
    public async Task LookupCoursesAsync_ShouldReturnCourses_WhenCatalogRespondsSuccessfully()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        var payload = new Response<List<CourseLookupDto>>(
            ResponseCode.Success,
            new List<CourseLookupDto>
            {
                new()
                {
                    Id = courseId,
                    Title = "Docker",
                    Price = 99m,
                    Status = "Published",
                    InstructorId = Guid.CreateVersion7()
                }
            });
        var json = JsonSerializer.Serialize(payload);
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://catalog-service") };
        var sut = new CatalogClient(httpClient, Mock.Of<ILogger<CatalogClient>>());

        // Act
        var serviceResponse = await sut.LookupCoursesAsync(new List<Guid> { courseId }, CancellationToken.None);

        // Assert
        var successResponse = serviceResponse.Should().BeOfType<Response<List<CourseLookupDto>>>().Subject;
        successResponse.Data.Should().ContainSingle(course => course.Id == courseId);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder(request));
        }
    }
}
