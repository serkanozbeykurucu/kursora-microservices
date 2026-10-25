using Asp.Versioning;
using Kursora.Core.Responses;
using Kursora.Identity.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Identity.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/auth")]
[ApiVersion("1.0")]
[Authorize]
public class SessionsController : ControllerBase
{
    private readonly ISessionService _sessionService;

    public SessionsController(ISessionService sessionService)
    {
        _sessionService = sessionService;
    }

    [HttpPost("logout")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Logout(CancellationToken cancellationToken)
    {
        return await _sessionService.LogoutAsync(cancellationToken);
    }
}
