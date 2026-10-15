namespace Kursora.Core.Settings;

public class ConsulSettings
{
    public const string SectionName = "Consul";

    public string Address { get; set; } = string.Empty;
    public ConsulRegistrationSettings Registration { get; set; } = new();
}
