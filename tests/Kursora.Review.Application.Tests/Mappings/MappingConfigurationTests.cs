using AutoMapper;
using FluentAssertions;
using Kursora.Review.Application.Mappings;

namespace Kursora.Review.Application.Tests.Mappings;

public class MappingConfigurationTests
{
    [Fact]
    public void AllProfiles_ShouldHaveValidConfiguration()
    {
        // Arrange
        var configuration = new MapperConfiguration(cfg => cfg.AddMaps(typeof(ReviewProfile).Assembly));

        // Act
        var configurationAction = () => configuration.AssertConfigurationIsValid();

        // Assert
        configurationAction.Should().NotThrow();
    }
}
