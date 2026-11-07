using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;

namespace Kursora.Review.Application.Interfaces.Services;

public interface IEnrollmentRecordService
{
    Task<IServiceResponse> AddFromOrderAsync(OrderCompleted message, CancellationToken cancellationToken = default);
}
