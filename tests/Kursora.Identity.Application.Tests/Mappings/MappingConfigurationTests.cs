using AutoMapper;
using AutoMapper.Internal;
using FluentAssertions;
using Kursora.Identity.Application.Dtos.AuthDtos;
using Kursora.Identity.Application.Dtos.UserDtos;
using Kursora.Identity.Application.Mappings;
using Kursora.Identity.Domain.Entities;

namespace Kursora.Identity.Application.Tests.Mappings;

public class MappingConfigurationTests
{
    private readonly MapperConfiguration _sut = new(cfg => cfg.AddMaps(typeof(UserProfile).Assembly));

    [Fact]
    public void AllProfiles_ShouldHaveValidConfiguration()
    {
        // Act
        var configurationAction = () => _sut.AssertConfigurationIsValid();

        // Assert
        configurationAction.Should().NotThrow();
    }

    [Theory]
    [InlineData(nameof(ApplicationUser.Id))]
    [InlineData(nameof(ApplicationUser.CreatedAt))]
    [InlineData(nameof(ApplicationUser.UpdatedAt))]
    [InlineData(nameof(ApplicationUser.IsDeleted))]
    [InlineData(nameof(ApplicationUser.CreatedBy))]
    [InlineData(nameof(ApplicationUser.UpdatedBy))]
    public void RegisterRequestToApplicationUser_ShouldIgnoreAuditMember(string auditMemberName)
    {
        // Arrange
        var typeMap = _sut.Internal().FindTypeMapFor<RegisterRequest, ApplicationUser>();

        // Act
        var propertyMap = typeMap.PropertyMaps.Single(map => map.DestinationName == auditMemberName);

        // Assert
        propertyMap.Ignored.Should().BeTrue();
    }

    [Theory]
    [InlineData(nameof(ApplicationUser.Id))]
    [InlineData(nameof(ApplicationUser.CreatedAt))]
    [InlineData(nameof(ApplicationUser.UpdatedAt))]
    [InlineData(nameof(ApplicationUser.IsDeleted))]
    [InlineData(nameof(ApplicationUser.CreatedBy))]
    [InlineData(nameof(ApplicationUser.UpdatedBy))]
    public void UpdateProfileRequestToApplicationUser_ShouldIgnoreAuditMember(string auditMemberName)
    {
        // Arrange
        var typeMap = _sut.Internal().FindTypeMapFor<UpdateProfileRequest, ApplicationUser>();

        // Act
        var propertyMap = typeMap.PropertyMaps.Single(map => map.DestinationName == auditMemberName);

        // Assert
        propertyMap.Ignored.Should().BeTrue();
    }
}
