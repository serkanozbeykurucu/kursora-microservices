using AutoMapper;
using Kursora.Catalog.Application.Mappings;

namespace Kursora.Catalog.Application.Tests.Mappings;

public class MappingConfigurationTests
{
    [Fact]
    public void AllProfiles_ShouldHaveValidConfiguration()
    {
        var configuration = new MapperConfiguration(cfg =>
        {
            cfg.AddMaps(typeof(CategoryProfile).Assembly);
        });

        configuration.AssertConfigurationIsValid();
    }
}
