using System.Security.Claims;
using Kursora.Core.Constants;
using Microsoft.AspNetCore.Http;

namespace Kursora.Core.Utilities;

public class UserUtility
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserUtility(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public virtual Guid CurrentUserId => GetUserId();

    public virtual bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    public virtual Guid GetUserId()
    {
        var userIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing or invalid.");
        }

        return userId;
    }

    public virtual string? GetUserEmail()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Email);
    }

    public virtual string? GetUserName()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Name);
    }

    public virtual string? GetFullName()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue(KursoraClaimTypes.FullName);
    }

    public virtual bool IsInRole(string role)
    {
        return _httpContextAccessor.HttpContext?.User?.IsInRole(role) == true;
    }
}
