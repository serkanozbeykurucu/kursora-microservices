using Kursora.Core.Responses;
using Kursora.Identity.Application.Dtos.AuthDtos;

namespace Kursora.Identity.Application.Interfaces.Services;

public interface IRegistrationService
{
    Task<IServiceResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
}
