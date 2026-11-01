using Kursora.Core.Requests;
using Kursora.Core.Responses;

namespace Kursora.Notification.Application.Interfaces.Services;

public interface INotificationService
{
    Task<IServiceResponse> GetMineAsync(PaginationRequestDto request, CancellationToken cancellationToken = default);

    Task<IServiceResponse> GetUnreadCountAsync(CancellationToken cancellationToken = default);

    Task<IServiceResponse> MarkAsReadAsync(Guid notificationId, CancellationToken cancellationToken = default);
}
