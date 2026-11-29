using FluentAssertions;
using Kursora.Ordering.Application.Checkout;

namespace Kursora.Ordering.Application.Tests.Checkout;

public class OrderNumberFormatterTests
{
    private readonly OrderNumberFormatter _sut = new();

    [Theory]
    [InlineData(2026, 1, "KRS-2026-000001")]
    [InlineData(2026, 42, "KRS-2026-000042")]
    [InlineData(2027, 123456, "KRS-2027-123456")]
    public void Format_ShouldReturnPaddedOrderNumber_WhenYearAndSequenceGiven(int year, int sequence, string expectedOrderNumber)
    {
        // Act
        var orderNumber = _sut.Format(year, sequence);

        // Assert
        orderNumber.Should().Be(expectedOrderNumber);
    }
}
