using Kursora.Core.Responses;

namespace Kursora.Catalog.Application.Interfaces.Services;

public interface ICoursePublishingService
{
    Task<IServiceResponse> PublishAsync(Guid id, CancellationToken cancellationToken = default);
}
