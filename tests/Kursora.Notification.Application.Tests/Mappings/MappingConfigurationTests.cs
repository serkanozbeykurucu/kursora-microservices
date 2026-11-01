using AutoMapper;
using FluentAssertions;
using Kursora.Notification.Application.Mappings;

namespace Kursora.Notification.Application.Tests.Mappings;

public class MappingConfigurationTests
{
    [Fact]
    public void AllProfiles_ShouldHaveValidConfiguration()
    {
        // Arrange
        var configuration = new MapperConfiguration(cfg => cfg.AddMaps(typeof(NotificationProfile).Assembly));

        // Act
        var configurationAction = () => configuration.AssertConfigurationIsValid();

        // Assert
        configurationAction.Should().NotThrow();
    }
}
