using Kursora.Ordering.Domain.Enums;

namespace Kursora.Ordering.Domain.Entities;

public class Order : BaseEntity
{
    public string OrderNumber { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? FailureReason { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public List<Enrollment> Enrollments { get; set; } = new();
}
