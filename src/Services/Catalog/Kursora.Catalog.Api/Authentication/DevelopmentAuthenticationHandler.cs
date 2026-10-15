using System.Security.Claims;
using System.Text.Encodings.Web;
using Kursora.Core.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Kursora.Catalog.Api.Authentication;

public class DevelopmentAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public DevelopmentAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(DevelopmentAuthenticationDefaults.UserIdHeaderName, out var userIdHeaderValues))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var userIdHeader = userIdHeaderValues.ToString();
        if (string.IsNullOrWhiteSpace(userIdHeader) || !Guid.TryParse(userIdHeader, out var userId))
        {
            return Task.FromResult(AuthenticateResult.Fail("X-Test-User-Id is missing or invalid."));
        }

        var userEmail = Request.Headers.TryGetValue(DevelopmentAuthenticationDefaults.UserEmailHeaderName, out var emailHeaderValues)
            ? emailHeaderValues.ToString()
            : "dev@kursora.dev";

        var userName = Request.Headers.TryGetValue(DevelopmentAuthenticationDefaults.UserNameHeaderName, out var nameHeaderValues)
            ? nameHeaderValues.ToString()
            : "Dev User";

        var userRole = Request.Headers.TryGetValue(DevelopmentAuthenticationDefaults.UserRoleHeaderName, out var roleHeaderValues)
            ? roleHeaderValues.ToString()
            : RoleConstants.Instructor;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Email, userEmail),
            new(ClaimTypes.Name, userName),
            new(KursoraClaimTypes.FullName, userName),
            new(ClaimTypes.Role, userRole)
        };

        var identity = new ClaimsIdentity(claims, DevelopmentAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, DevelopmentAuthenticationDefaults.AuthenticationScheme);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
