namespace Kursora.Ordering.Application.Checkout;

public class OrderNumberFormatter
{
    public string Format(int year, int sequence)
    {
        return $"KRS-{year}-{sequence:D6}";
    }
}
