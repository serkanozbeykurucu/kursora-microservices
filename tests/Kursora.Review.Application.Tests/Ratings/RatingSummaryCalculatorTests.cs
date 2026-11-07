using FluentAssertions;
using Kursora.Review.Application.Dtos.ReviewDtos;
using Kursora.Review.Application.Ratings;

namespace Kursora.Review.Application.Tests.Ratings;

public class RatingSummaryCalculatorTests
{
    [Fact]
    public void ApplyCreate_ShouldRecalculateAverageAndDistribution()
    {
        // Arrange
        var currentSummary = new RatingSummaryDto
        {
            Average = 4m,
            Count = 1,
            Distribution = new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 1, [5] = 0 }
        };

        // Act
        var updatedSummary = RatingSummaryCalculator.ApplyCreate(currentSummary, 5);

        // Assert
        updatedSummary.Count.Should().Be(2);
        updatedSummary.Average.Should().Be(4.5m);
        updatedSummary.Distribution[5].Should().Be(1);
        updatedSummary.Distribution[4].Should().Be(1);
    }

    [Fact]
    public void ApplyDelete_ShouldReturnZeroAverage_WhenLastReviewRemoved()
    {
        // Arrange
        var currentSummary = new RatingSummaryDto
        {
            Average = 5m,
            Count = 1,
            Distribution = new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 1 }
        };

        // Act
        var updatedSummary = RatingSummaryCalculator.ApplyDelete(currentSummary, 5);

        // Assert
        updatedSummary.Count.Should().Be(0);
        updatedSummary.Average.Should().Be(0m);
        updatedSummary.Distribution[5].Should().Be(0);
    }
}
