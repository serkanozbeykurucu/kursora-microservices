using FluentAssertions;
using Kursora.Ordering.Domain.Entities;
using Kursora.Ordering.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Ordering.Api.Tests;

public class DbContextAuditIntegrationTests : OrderingApiFixture
{
    public DbContextAuditIntegrationTests(OrderingWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldAssignGuidV7AndAuditFields_WhenEntityIsAdded()
    {
        // Arrange
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
        var cart = new Cart { UserId = Guid.NewGuid() };

        // Act
        await dbContext.Carts.AddAsync(cart);
        await dbContext.SaveChangesAsync();

        // Assert
        cart.Id.Should().NotBe(Guid.Empty);
        cart.Id.Version.Should().Be(7);
        cart.IsDeleted.Should().BeFalse();
        cart.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(10));
        cart.CreatedBy.Should().NotBeNullOrWhiteSpace();
    }
}
