using Kursora.Core.Responses;
using Kursora.Identity.Application.Dtos.UserDtos;

namespace Kursora.Identity.Application.Interfaces.Services;

public interface IUserService
{
    Task<IServiceResponse> GetMeAsync(CancellationToken cancellationToken = default);

    Task<IServiceResponse> UpdateMeAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default);

    Task<IServiceResponse> GetListAsync(UserSearchRequest request, CancellationToken cancellationToken = default);

    Task<IServiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IServiceResponse> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);

    Task<IServiceResponse> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
