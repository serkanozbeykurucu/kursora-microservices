using System.Security.Claims;
using System.Text.Encodings.Web;
using Kursora.Core.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kursora.Api.Common.Authentication;

public class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";
    public const string HeaderPrefix = "Test ";
    public const char FieldSeparator = '|';

    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    public static string BuildHeaderValue(Guid userId, string email, string role, string fullName)
    {
        return $"{HeaderPrefix}{userId}{FieldSeparator}{email}{FieldSeparator}{role}{FieldSeparator}{fullName}";
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorizationHeader = Request.Headers.Authorization.ToString();

        if (!authorizationHeader.StartsWith(HeaderPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var headerFields = authorizationHeader[HeaderPrefix.Length..].Split(FieldSeparator);
        var hasAllFields = headerFields.Length == 4 && Guid.TryParse(headerFields[0], out _);

        if (!hasAllFields)
        {
            return Task.FromResult(AuthenticateResult.Fail("Test authorization header must be 'Test <userId>|<email>|<role>|<fullName>'."));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, headerFields[0]),
            new(ClaimTypes.Email, headerFields[1]),
            new(ClaimTypes.Name, headerFields[1]),
            new(KursoraClaimTypes.FullName, headerFields[3])
        };

        var roles = headerFields[2].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var claimsIdentity = new ClaimsIdentity(claims, SchemeName);
        var authenticationTicket = new AuthenticationTicket(new ClaimsPrincipal(claimsIdentity), SchemeName);

        return Task.FromResult(AuthenticateResult.Success(authenticationTicket));
    }
}
