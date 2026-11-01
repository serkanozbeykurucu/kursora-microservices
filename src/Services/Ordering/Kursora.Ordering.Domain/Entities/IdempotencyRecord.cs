namespace Kursora.Ordering.Domain.Entities;

public class IdempotencyRecord : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public int ResponseCode { get; set; }
    public string ResponseBody { get; set; } = string.Empty;
}
