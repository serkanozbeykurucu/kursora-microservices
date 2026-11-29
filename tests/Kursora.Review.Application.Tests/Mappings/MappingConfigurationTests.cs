using AutoMapper;
using AutoMapper.Internal;
using FluentAssertions;
using Kursora.Review.Application.Dtos.ReviewDtos;
using Kursora.Review.Application.Mappings;
using ReviewEntity = Kursora.Review.Domain.Entities.Review;

namespace Kursora.Review.Application.Tests.Mappings;

public class MappingConfigurationTests
{
    private readonly MapperConfiguration _sut = new(cfg => cfg.AddMaps(typeof(ReviewProfile).Assembly));

    [Fact]
    public void AllProfiles_ShouldHaveValidConfiguration()
    {
        // Arrange
        // Act
        var configurationAction = () => _sut.AssertConfigurationIsValid();

        // Assert
        configurationAction.Should().NotThrow();
    }

    [Theory]
    [InlineData(nameof(ReviewEntity.Id))]
    [InlineData(nameof(ReviewEntity.CreatedAt))]
    [InlineData(nameof(ReviewEntity.UpdatedAt))]
    [InlineData(nameof(ReviewEntity.IsDeleted))]
    [InlineData(nameof(ReviewEntity.CreatedBy))]
    [InlineData(nameof(ReviewEntity.UpdatedBy))]
    public void CreateReviewRequestToReview_ShouldIgnoreAuditMember(string auditMemberName)
    {
        // Arrange
        var typeMap = _sut.Internal().FindTypeMapFor<CreateReviewRequest, ReviewEntity>();

        // Act
        var propertyMap = typeMap.PropertyMaps.Single(map => map.DestinationName == auditMemberName);

        // Assert
        propertyMap.Ignored.Should().BeTrue();
    }

    [Theory]
    [InlineData(nameof(ReviewEntity.Id))]
    [InlineData(nameof(ReviewEntity.CreatedAt))]
    [InlineData(nameof(ReviewEntity.UpdatedAt))]
    [InlineData(nameof(ReviewEntity.IsDeleted))]
    [InlineData(nameof(ReviewEntity.CreatedBy))]
    [InlineData(nameof(ReviewEntity.UpdatedBy))]
    public void UpdateReviewRequestToReview_ShouldIgnoreAuditMember(string auditMemberName)
    {
        // Arrange
        var typeMap = _sut.Internal().FindTypeMapFor<UpdateReviewRequest, ReviewEntity>();

        // Act
        var propertyMap = typeMap.PropertyMaps.Single(map => map.DestinationName == auditMemberName);

        // Assert
        propertyMap.Ignored.Should().BeTrue();
    }
}
