using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Identity.Application.Interfaces.Services;
using Kursora.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Kursora.Identity.Application.Services;

public class SessionService : ISessionService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly UserUtility _userUtility;
    private readonly ILogger<SessionService> _logger;

    public SessionService(UserManager<ApplicationUser> userManager, UserUtility userUtility, ILogger<SessionService> logger)
    {
        _userManager = userManager;
        _userUtility = userUtility;
        _logger = logger;
    }

    public async Task<IServiceResponse> LogoutAsync(CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var currentUser = await _userManager.FindByIdAsync(currentUserId.ToString());
        if (currentUser is null)
        {
            return new Response(ResponseCode.NotFound, "User not found.");
        }

        var updateStampResult = await _userManager.UpdateSecurityStampAsync(currentUser);
        if (!updateStampResult.Succeeded)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", updateStampResult.Errors.Select(error => error.Description)));
        }

        _logger.LogInformation("User logged out. UserId: {UserId}", currentUserId);

        return new Response(ResponseCode.Success, "Logged out.");
    }
}
