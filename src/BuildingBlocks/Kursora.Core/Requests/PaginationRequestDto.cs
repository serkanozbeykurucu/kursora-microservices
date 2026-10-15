namespace Kursora.Core.Requests;

public class PaginationRequestDto
{
    private const int _maxPageSize = 100;
    private int _pageSize = 20;

    public int PageNumber { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 or > _maxPageSize ? _maxPageSize : value;
    }
}
