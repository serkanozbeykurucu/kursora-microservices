using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Mappings;
using Kursora.Catalog.Application.Services;
using Kursora.Catalog.Application.Tests.Support;
using Kursora.Catalog.Domain.Entities;
using Kursora.Catalog.Domain.Enums;
using Kursora.Core.Responses;
using Moq;

namespace Kursora.Catalog.Application.Tests.Services;

public class CourseLookupServiceTests
{
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<IValidator<CourseLookupRequest>> _lookupValidator = new();
    private readonly IMapper _mapper;
    private readonly CourseLookupService _sut;

    public CourseLookupServiceTests()
    {
        _mapper = new MapperConfiguration(configuration =>
        {
            configuration.AddProfile<CourseProfile>();
            configuration.AddProfile<CategoryProfile>();
        }).CreateMapper();

        _sut = new CourseLookupService(_courseRepository.Object, _lookupValidator.Object, _mapper);
    }

    [Fact]
    public async Task LookupAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        var request = new CourseLookupRequest();
        _lookupValidator.Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[]
        {
            new ValidationFailure(nameof(CourseLookupRequest.CourseIds), "At least one course id is required.")
        }));

        // Act
        var serviceResponse = await _sut.LookupAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task LookupAsync_ShouldReturnSuccessWithMatchingCourses_WhenRequestIsValid()
    {
        // Arrange
        var foundCourse = new Course
        {
            Id = Guid.CreateVersion7(),
            Title = "Intro to C#",
            Price = 99,
            Status = CourseStatus.Published,
            InstructorId = Guid.CreateVersion7()
        };
        var otherCourse = new Course { Id = Guid.CreateVersion7(), Title = "Other", Status = CourseStatus.Draft };
        var request = new CourseLookupRequest { CourseIds = new List<Guid> { foundCourse.Id, foundCourse.Id } };
        _lookupValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _courseRepository
            .Setup(repository => repository.GetQueryable())
            .Returns(new AsyncEnumerableQuery<Course>(new List<Course> { foundCourse, otherCourse }));

        // Act
        var serviceResponse = await _sut.LookupAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        var lookupResponse = serviceResponse.Should().BeOfType<Response<List<CourseLookupDto>>>().Subject;
        lookupResponse.Data.Should().ContainSingle().Which.Id.Should().Be(foundCourse.Id);
    }

    [Fact]
    public async Task LookupAsync_ShouldReturnBadRequest_WhenMoreThanFiftyIdsAreProvided()
    {
        // Arrange
        var request = new CourseLookupRequest
        {
            CourseIds = Enumerable.Range(0, 51).Select(_ => Guid.CreateVersion7()).ToList()
        };
        _lookupValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[]
            {
                new ValidationFailure(nameof(CourseLookupRequest.CourseIds), "A maximum of 50 course ids is allowed.")
            }));

        // Act
        var serviceResponse = await _sut.LookupAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
        serviceResponse.Message.Should().Contain("50");
    }
}
