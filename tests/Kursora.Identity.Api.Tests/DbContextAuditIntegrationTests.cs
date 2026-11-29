using FluentAssertions;
using Kursora.Identity.Domain.Entities;
using Kursora.Identity.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Identity.Api.Tests;

public class DbContextAuditIntegrationTests : IdentityApiFixture
{
    public DbContextAuditIntegrationTests(IdentityWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldAssignGuidV7AndAuditFields_WhenEntityIsAdded()
    {
        // Arrange
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var uniqueSuffix = Guid.CreateVersion7().ToString("N");
        var user = new ApplicationUser
        {
            UserName = $"audit-{uniqueSuffix}@kursora.dev",
            NormalizedUserName = $"AUDIT-{uniqueSuffix}@KURSORA.DEV".ToUpperInvariant(),
            Email = $"audit-{uniqueSuffix}@kursora.dev",
            NormalizedEmail = $"AUDIT-{uniqueSuffix}@KURSORA.DEV".ToUpperInvariant(),
            FullName = "Audit User"
        };

        // Act
        await dbContext.Users.AddAsync(user);
        await dbContext.SaveChangesAsync();

        // Assert
        user.Id.Should().NotBe(Guid.Empty);
        user.Id.Version.Should().Be(7);
        user.IsDeleted.Should().BeFalse();
        user.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(10));
        user.CreatedBy.Should().NotBeNullOrWhiteSpace();
    }
}
