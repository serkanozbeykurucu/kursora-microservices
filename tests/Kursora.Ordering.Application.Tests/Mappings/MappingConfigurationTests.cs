using AutoMapper;
using FluentAssertions;
using Kursora.Ordering.Application.Mappings;

namespace Kursora.Ordering.Application.Tests.Mappings;

public class MappingConfigurationTests
{
    [Fact]
    public void AllProfiles_ShouldHaveValidConfiguration()
    {
        // Arrange
        var configuration = new MapperConfiguration(cfg => cfg.AddMaps(typeof(CartProfile).Assembly));

        // Act
        var configurationAction = () => configuration.AssertConfigurationIsValid();

        // Assert
        configurationAction.Should().NotThrow();
    }
}
