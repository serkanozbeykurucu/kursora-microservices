using Kursora.Core.Responses;
using Kursora.Identity.Application.Dtos.UserDtos;

namespace Kursora.Identity.Application.Interfaces.Repositories;

public interface IUserReadRepository
{
    Task<PaginatedResponse<UserWithRoleRow>> SearchAsync(UserSearchRequest request, CancellationToken cancellationToken = default);
}
