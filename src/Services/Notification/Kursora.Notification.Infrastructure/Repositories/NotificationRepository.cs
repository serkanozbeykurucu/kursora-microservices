using Kursora.Notification.Application.Interfaces.Repositories;
using Kursora.Notification.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NotificationEntity = Kursora.Notification.Domain.Entities.Notification;

namespace Kursora.Notification.Infrastructure.Repositories;

public class NotificationRepository : GenericRepository<NotificationEntity>, INotificationRepository
{
    public NotificationRepository(NotificationDbContext context) : base(context)
    {
    }

    public async Task<NotificationEntity?> GetBySourceEventIdAsync(Guid sourceEventId, CancellationToken cancellationToken = default)
    {
        return await _dbSet.AsNoTracking().FirstOrDefaultAsync(notification => notification.SourceEventId == sourceEventId, cancellationToken);
    }
}
