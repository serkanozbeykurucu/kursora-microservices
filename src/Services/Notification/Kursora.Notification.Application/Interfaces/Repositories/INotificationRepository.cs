using NotificationEntity = Kursora.Notification.Domain.Entities.Notification;

namespace Kursora.Notification.Application.Interfaces.Repositories;

public interface INotificationRepository : IGenericRepository<NotificationEntity>
{
    Task<NotificationEntity?> GetBySourceEventIdAsync(Guid sourceEventId, CancellationToken cancellationToken = default);
}
