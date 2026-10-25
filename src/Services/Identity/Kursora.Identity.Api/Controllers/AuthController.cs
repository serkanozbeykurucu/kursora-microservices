using Asp.Versioning;
using Kursora.Core.Responses;
using Kursora.Identity.Application.Dtos.AuthDtos;
using Kursora.Identity.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Identity.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/auth")]
[ApiVersion("1.0")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IRegistrationService _registrationService;

    public AuthController(IRegistrationService registrationService)
    {
        _registrationService = registrationService;
    }

    [HttpPost("registration")]
    [ProducesResponseType(typeof(Response<RegisteredUserDto>), StatusCodes.Status201Created)]
    public async Task<IServiceResponse> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        return await _registrationService.RegisterAsync(request, cancellationToken);
    }
}
