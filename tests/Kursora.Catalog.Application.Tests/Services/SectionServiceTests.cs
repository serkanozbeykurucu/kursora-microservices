using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Catalog.Application.Dtos.SectionDtos;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Mappings;
using Kursora.Catalog.Application.Services;
using Kursora.Catalog.Domain.Entities;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Kursora.Catalog.Application.Tests.Services;

public class SectionServiceTests
{
    private readonly Mock<IGenericRepository<Section>> _sectionRepository = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICacheService> _cacheService = new();
    private readonly Mock<IValidator<CreateSectionRequest>> _createValidator = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly IMapper _mapper;
    private readonly SectionService _sut;
    private readonly Guid _instructorId = Guid.CreateVersion7();
    private readonly Guid _courseId = Guid.CreateVersion7();

    public SectionServiceTests()
    {
        _mapper = new MapperConfiguration(configuration =>
        {
            configuration.AddProfile<CourseProfile>();
            configuration.AddProfile<SectionProfile>();
        }).CreateMapper();

        _userUtility.Setup(utility => utility.GetUserId()).Returns(_instructorId);
        _cacheService
            .Setup(cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _sut = new SectionService(
            _sectionRepository.Object,
            _courseRepository.Object,
            _cacheService.Object,
            _createValidator.Object,
            _mapper,
            _userUtility.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnForbidden_WhenCallerIsNotOwner()
    {
        // Arrange
        var request = new CreateSectionRequest { Title = "Intro", Order = 1 };
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Course { Id = _courseId, InstructorId = Guid.CreateVersion7() });

        // Act
        var serviceResponse = await _sut.CreateAsync(_courseId, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnCreated_WhenCallerOwnsCourse()
    {
        // Arrange
        var request = new CreateSectionRequest { Title = "Intro", Order = 1 };
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Course { Id = _courseId, InstructorId = _instructorId });
        _sectionRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Section>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Section section, CancellationToken _) =>
            {
                section.Id = Guid.CreateVersion7();
                return section;
            });

        // Act
        var serviceResponse = await _sut.CreateAsync(_courseId, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNotFound_WhenSectionDoesNotBelongToCourse()
    {
        // Arrange
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Course { Id = _courseId, InstructorId = _instructorId });
        _sectionRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Section, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Section?)null);

        // Act
        var serviceResponse = await _sut.DeleteAsync(_courseId, Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }
}
