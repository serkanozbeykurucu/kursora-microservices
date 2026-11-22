using Consul;
using Kursora.Core.Settings;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kursora.Api.Common.Consul;

public class ConsulRegistrationHostedService : IHostedService
{
    private readonly IConsulClient _consulClient;
    private readonly ConsulSettings _consulSettings;
    private readonly ILogger<ConsulRegistrationHostedService> _logger;
    private string? _registeredServiceId;

    public ConsulRegistrationHostedService(IConsulClient consulClient, IOptions<ConsulSettings> consulOptions, ILogger<ConsulRegistrationHostedService> logger)
    {
        _consulClient = consulClient;
        _consulSettings = consulOptions.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var registration = _consulSettings.Registration;
        if (string.IsNullOrWhiteSpace(registration.ServiceName))
        {
            _logger.LogWarning("Consul registration skipped: ServiceName is empty.");
            return;
        }

        if (registration.Port <= 0)
        {
            _logger.LogWarning("Consul registration skipped: Port is not configured.");
            return;
        }

        var hostname = Environment.MachineName;
        var serviceId = $"{registration.ServiceName}-{hostname}-{registration.Port}";
        var instanceAddress = ResolveInstanceAddress(registration, hostname);
        var healthCheckHost = ResolveHealthCheckHost(registration, instanceAddress);
        var healthCheckUrl = $"http://{healthCheckHost}:{registration.Port}/health/ready";

        var agentRegistration = new AgentServiceRegistration
        {
            ID = serviceId,
            Name = registration.ServiceName,
            Address = instanceAddress,
            Port = registration.Port,
            Tags = ["v1", "kursora"],
            Check = new AgentServiceCheck
            {
                HTTP = healthCheckUrl,
                Interval = TimeSpan.FromSeconds(10),
                Timeout = TimeSpan.FromSeconds(5),
                DeregisterCriticalServiceAfter = TimeSpan.FromMinutes(1)
            }
        };

        await _consulClient.Agent.ServiceRegister(agentRegistration, cancellationToken);
        _registeredServiceId = serviceId;

        _logger.LogInformation(
            "Registered with Consul. ServiceName: {ServiceName}, ServiceId: {ServiceId}, Address: {Address}, HealthCheckUrl: {HealthCheckUrl}",
            registration.ServiceName,
            serviceId,
            instanceAddress,
            healthCheckUrl);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_registeredServiceId))
        {
            return;
        }

        await _consulClient.Agent.ServiceDeregister(_registeredServiceId, cancellationToken);

        _logger.LogInformation("Deregistered from Consul. ServiceId: {ServiceId}", _registeredServiceId);
    }

    private static string ResolveInstanceAddress(ConsulRegistrationSettings registration, string hostname)
    {
        if (string.IsNullOrWhiteSpace(registration.Address))
        {
            return hostname;
        }

        var addressMatchesServiceName = string.Equals(registration.Address, registration.ServiceName, StringComparison.OrdinalIgnoreCase);

        if (addressMatchesServiceName)
        {
            return hostname;
        }

        return registration.Address;
    }

    private static string ResolveHealthCheckHost(ConsulRegistrationSettings registration, string instanceAddress)
    {
        if (string.IsNullOrWhiteSpace(registration.HealthCheckAddress))
        {
            return instanceAddress;
        }

        var healthCheckMatchesServiceName = string.Equals(registration.HealthCheckAddress, registration.ServiceName, StringComparison.OrdinalIgnoreCase);

        if (healthCheckMatchesServiceName)
        {
            return instanceAddress;
        }

        return registration.HealthCheckAddress;
    }
}
