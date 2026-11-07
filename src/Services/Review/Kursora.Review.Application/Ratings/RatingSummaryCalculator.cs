using Kursora.Review.Application.Dtos.ReviewDtos;

namespace Kursora.Review.Application.Ratings;

public static class RatingSummaryCalculator
{
    public static RatingSummaryDto ApplyCreate(RatingSummaryDto currentSummary, int newRating)
    {
        var distribution = CloneDistribution(currentSummary.Distribution);
        distribution[newRating] = distribution[newRating] + 1;

        var newCount = currentSummary.Count + 1;
        var totalScore = (currentSummary.Average * currentSummary.Count) + newRating;

        return new RatingSummaryDto
        {
            Average = RoundAverage(totalScore / newCount),
            Count = newCount,
            Distribution = distribution
        };
    }

    public static RatingSummaryDto ApplyUpdate(RatingSummaryDto currentSummary, int previousRating, int newRating)
    {
        if (previousRating == newRating)
        {
            return currentSummary;
        }

        var distribution = CloneDistribution(currentSummary.Distribution);
        distribution[previousRating] = Math.Max(0, distribution[previousRating] - 1);
        distribution[newRating] = distribution[newRating] + 1;

        var totalScore = (currentSummary.Average * currentSummary.Count) - previousRating + newRating;

        return new RatingSummaryDto
        {
            Average = currentSummary.Count == 0 ? 0m : RoundAverage(totalScore / currentSummary.Count),
            Count = currentSummary.Count,
            Distribution = distribution
        };
    }

    public static RatingSummaryDto ApplyDelete(RatingSummaryDto currentSummary, int removedRating)
    {
        var distribution = CloneDistribution(currentSummary.Distribution);
        distribution[removedRating] = Math.Max(0, distribution[removedRating] - 1);

        var newCount = Math.Max(0, currentSummary.Count - 1);
        if (newCount == 0)
        {
            return new RatingSummaryDto
            {
                Average = 0m,
                Count = 0,
                Distribution = distribution
            };
        }

        var totalScore = (currentSummary.Average * currentSummary.Count) - removedRating;

        return new RatingSummaryDto
        {
            Average = RoundAverage(totalScore / newCount),
            Count = newCount,
            Distribution = distribution
        };
    }

    public static RatingSummaryDto FromDistribution(Dictionary<int, int> distribution)
    {
        var normalizedDistribution = CloneDistribution(distribution);
        var count = normalizedDistribution.Values.Sum();
        if (count == 0)
        {
            return new RatingSummaryDto
            {
                Average = 0m,
                Count = 0,
                Distribution = normalizedDistribution
            };
        }

        var totalScore = normalizedDistribution.Sum(entry => entry.Key * entry.Value);

        return new RatingSummaryDto
        {
            Average = RoundAverage((decimal)totalScore / count),
            Count = count,
            Distribution = normalizedDistribution
        };
    }

    private static Dictionary<int, int> CloneDistribution(Dictionary<int, int> sourceDistribution)
    {
        return new Dictionary<int, int>
        {
            [1] = sourceDistribution.GetValueOrDefault(1),
            [2] = sourceDistribution.GetValueOrDefault(2),
            [3] = sourceDistribution.GetValueOrDefault(3),
            [4] = sourceDistribution.GetValueOrDefault(4),
            [5] = sourceDistribution.GetValueOrDefault(5)
        };
    }

    private static decimal RoundAverage(decimal average)
    {
        return Math.Round(average, 2, MidpointRounding.AwayFromZero);
    }
}
