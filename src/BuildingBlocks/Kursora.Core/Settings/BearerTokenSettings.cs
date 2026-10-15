namespace Kursora.Core.Settings;

public class BearerTokenSettings
{
    public const string SectionName = "BearerToken";

    public int AccessTokenExpirationMinutes { get; set; } = 15;
    public int RefreshTokenExpirationDays { get; set; } = 7;
}
