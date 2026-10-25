using Kursora.Core.Responses;

namespace Kursora.Identity.Application.Interfaces.Services;

public interface ISessionService
{
    Task<IServiceResponse> LogoutAsync(CancellationToken cancellationToken = default);
}
