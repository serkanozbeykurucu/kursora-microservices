using AutoMapper;
using AutoMapper.Internal;
using FluentAssertions;
using Kursora.Catalog.Application.Mappings;
using Kursora.Catalog.Domain.Abstract;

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

    [Fact]
    public void RequestToEntityMaps_ShouldIgnoreAuditFields()
    {
        // Arrange
        var auditMemberNames = new List<string>
        {
            nameof(IEntity.Id),
            nameof(IEntity.IsDeleted),
            nameof(IEntity.CreatedAt),
            nameof(IEntity.UpdatedAt),
            nameof(IEntity.CreatedBy),
            nameof(IEntity.UpdatedBy)
        };
        var configuration = new MapperConfiguration(cfg =>
        {
            cfg.AddMaps(typeof(CategoryProfile).Assembly);
        });

        // Act
        var requestToEntityMaps = configuration.Internal().GetAllTypeMaps()
            .Where(typeMap => typeMap.SourceType.Name.EndsWith("Request") && typeof(IEntity).IsAssignableFrom(typeMap.DestinationType))
            .ToList();
        var unignoredAuditMembers = requestToEntityMaps
            .SelectMany(typeMap => typeMap.PropertyMaps
                .Where(propertyMap => auditMemberNames.Contains(propertyMap.DestinationName) && !propertyMap.Ignored)
                .Select(propertyMap => $"{typeMap.SourceType.Name} -> {typeMap.DestinationType.Name}.{propertyMap.DestinationName}"))
            .ToList();

        // Assert
        requestToEntityMaps.Should().NotBeEmpty();
        unignoredAuditMembers.Should().BeEmpty();
    }
}
