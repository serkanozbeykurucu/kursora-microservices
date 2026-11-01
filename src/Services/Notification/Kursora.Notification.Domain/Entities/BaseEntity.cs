using Kursora.Notification.Domain.Abstract;

namespace Kursora.Notification.Domain.Entities;

public abstract class BaseEntity : IEntity
{
    public Guid Id { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
}
