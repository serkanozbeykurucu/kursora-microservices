namespace Kursora.Review.Application.Dtos.ReviewDtos;

public class RatingSummaryDto
{
    public decimal Average { get; set; }
    public int Count { get; set; }
    public Dictionary<int, int> Distribution { get; set; } = new();
}
