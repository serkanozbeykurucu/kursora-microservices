using FluentAssertions;
using Kursora.Review.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using ReviewEntity = Kursora.Review.Domain.Entities.Review;

namespace Kursora.Review.Api.Tests;

public class DbContextAuditIntegrationTests : ReviewApiFixture
{
    public DbContextAuditIntegrationTests(ReviewWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldAssignGuidV7AndAuditFields_WhenEntityIsAdded()
    {
        // Arrange
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ReviewDbContext>();
        var review = new ReviewEntity
        {
            CourseId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            UserName = "Audit Student",
            Rating = 5,
            Comment = "Audit comment."
        };

        // Act
        await dbContext.Reviews.AddAsync(review);
        await dbContext.SaveChangesAsync();

        // Assert
        review.Id.Should().NotBe(Guid.Empty);
        review.Id.Version.Should().Be(7);
        review.IsDeleted.Should().BeFalse();
        review.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(10));
        review.CreatedBy.Should().NotBeNullOrWhiteSpace();
    }
}
