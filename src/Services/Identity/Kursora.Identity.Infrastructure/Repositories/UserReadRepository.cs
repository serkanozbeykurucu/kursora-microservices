using Kursora.Core.Responses;
using Kursora.Identity.Application.Dtos.UserDtos;
using Kursora.Identity.Application.Interfaces.Repositories;
using Kursora.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Identity.Infrastructure.Repositories;

public class UserReadRepository : IUserReadRepository
{
    private readonly IdentityDbContext _context;

    public UserReadRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<PaginatedResponse<UserWithRoleRow>> SearchAsync(UserSearchRequest request, CancellationToken cancellationToken = default)
    {
        var usersWithRolesQuery =
            from user in _context.Users.AsNoTracking()
            join userRole in _context.UserRoles.AsNoTracking() on user.Id equals userRole.UserId into userRoles
            from userRole in userRoles.DefaultIfEmpty()
            join role in _context.Roles.AsNoTracking() on userRole.RoleId equals role.Id into roles
            from role in roles.DefaultIfEmpty()
            select new UserWithRoleRow
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                Role = role != null ? role.Name ?? string.Empty : string.Empty,
                CreatedAt = user.CreatedAt
            };

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var searchTerm = request.Search.Trim().ToUpperInvariant();
            usersWithRolesQuery = usersWithRolesQuery.Where(row =>
                row.Email.ToUpper().Contains(searchTerm) ||
                row.FullName.ToUpper().Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            var roleFilter = request.Role.Trim();
            usersWithRolesQuery = usersWithRolesQuery.Where(row => row.Role == roleFilter);
        }

        usersWithRolesQuery = usersWithRolesQuery.OrderBy(row => row.Email);

        var totalCount = await usersWithRolesQuery.CountAsync(cancellationToken);
        var items = await usersWithRolesQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResponse<UserWithRoleRow>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
