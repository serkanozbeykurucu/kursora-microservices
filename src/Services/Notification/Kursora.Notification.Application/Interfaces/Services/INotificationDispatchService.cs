using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;

namespace Kursora.Notification.Application.Interfaces.Services;

public interface INotificationDispatchService
{
    Task<IServiceResponse> DispatchUserRegisteredAsync(UserRegistered message, CancellationToken cancellationToken = default);

    Task<IServiceResponse> DispatchOrderCompletedAsync(OrderCompleted message, CancellationToken cancellationToken = default);

    Task<IServiceResponse> DispatchOrderPaymentFailedAsync(OrderPaymentFailed message, CancellationToken cancellationToken = default);

    Task<IServiceResponse> DispatchCoursePublishedAsync(CoursePublished message, CancellationToken cancellationToken = default);
}
