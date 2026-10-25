using FluentAssertions;
using Kursora.Catalog.Domain.Entities;
using Kursora.Catalog.Infrastructure.Persistence;
using Kursora.Identity.Infrastructure.Persistence.Seed;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Catalog.Api.Tests;

public class DbContextAuditIntegrationTests : CatalogApiFixture
{
    public DbContextAuditIntegrationTests(CatalogWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldAssignGuidV7AndAuditFields_WhenEntityIsAdded()
    {
        // Arrange
        await Factory.AuthenticateCatalogAsAsync("admin@kursora.dev", IdentitySeedConstants.SeedPassword);
        using var scope = Factory.CatalogServices.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var category = new Category
        {
            Name = $"Audit Category {Guid.CreateVersion7():N}",
            Slug = $"audit-category-{Guid.CreateVersion7():N}"
        };

        // Act
        await dbContext.Categories.AddAsync(category);
        await dbContext.SaveChangesAsync();

        // Assert
        category.Id.Should().NotBe(Guid.Empty);
        category.Id.Version.Should().Be(7);
        category.IsDeleted.Should().BeFalse();
        category.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(10));
        category.CreatedBy.Should().NotBeNullOrWhiteSpace();
    }
}
