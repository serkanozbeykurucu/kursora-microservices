using FluentAssertions;
using Kursora.Catalog.Infrastructure.Persistence.Seed;

namespace Kursora.Catalog.Application.Tests.Seed;

public class CatalogSeedConstantsTests
{
    [Fact]
    public void SeedConstants_ShouldExposeStableInstructorIds()
    {
        // Assert
        CatalogSeedConstants.AyseInstructorId.Should().NotBe(Guid.Empty);
        CatalogSeedConstants.JohnInstructorId.Should().NotBe(Guid.Empty);
        CatalogSeedConstants.AyseInstructorId.Should().NotBe(CatalogSeedConstants.JohnInstructorId);
    }
}
