namespace Kursora.Core.Settings;

public class ConsulRegistrationSettings
{
    public string ServiceName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int Port { get; set; }
    public string? HealthCheckAddress { get; set; }
}
