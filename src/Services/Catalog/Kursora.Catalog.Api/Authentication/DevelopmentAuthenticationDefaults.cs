namespace Kursora.Catalog.Api.Authentication;

public static class DevelopmentAuthenticationDefaults
{
    public const string AuthenticationScheme = "Development";

    public const string UserIdHeaderName = "X-Test-User-Id";
    public const string UserEmailHeaderName = "X-Test-User-Email";
    public const string UserNameHeaderName = "X-Test-User-Name";
    public const string UserRoleHeaderName = "X-Test-User-Role";
}
