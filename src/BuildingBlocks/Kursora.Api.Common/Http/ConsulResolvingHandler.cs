using System.Collections.Concurrent;
using Consul;
using Microsoft.Extensions.Logging;

namespace Kursora.Api.Common.Http;

public class ConsulResolvingHandler : DelegatingHandler
{
    private static readonly TimeSpan _cacheDuration = TimeSpan.FromSeconds(5);

    private readonly IConsulClient _consulClient;
    private readonly ILogger<ConsulResolvingHandler> _logger;
    private readonly ConcurrentDictionary<string, CachedServiceInstances> _cache = new();
    private readonly ConcurrentDictionary<string, int> _roundRobinCounters = new();

    public ConsulResolvingHandler(IConsulClient consulClient, ILogger<ConsulResolvingHandler> logger)
    {
        _consulClient = consulClient;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri is null)
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var serviceName = request.RequestUri.Host;
        if (!serviceName.EndsWith("-service", StringComparison.OrdinalIgnoreCase))
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var healthyInstance = await ResolveHealthyInstanceAsync(serviceName, cancellationToken);
        if (healthyInstance is null)
        {
            _logger.LogWarning("No healthy Consul instances found. ServiceName: {ServiceName}", serviceName);
            throw new HttpRequestException($"No healthy instances found for service '{serviceName}'.");
        }

        var builder = new UriBuilder(request.RequestUri)
        {
            Host = healthyInstance.Address,
            Port = healthyInstance.Port
        };
        request.RequestUri = builder.Uri;

        return await base.SendAsync(request, cancellationToken);
    }

    private async Task<ServiceInstance?> ResolveHealthyInstanceAsync(string serviceName, CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(serviceName, out var cachedInstances) && cachedInstances.ExpiresAtUtc > DateTime.UtcNow && cachedInstances.Instances.Count > 0)
        {
            return PickRoundRobin(serviceName, cachedInstances.Instances);
        }

        var queryResult = await _consulClient.Health.Service(serviceName, tag: null, passingOnly: true, cancellationToken);
        var healthyInstances = queryResult.Response
            .Select(entry => new ServiceInstance(entry.Service.Address, entry.Service.Port))
            .Where(instance => !string.IsNullOrWhiteSpace(instance.Address) && instance.Port > 0)
            .ToList();

        _cache[serviceName] = new CachedServiceInstances(healthyInstances, DateTime.UtcNow.Add(_cacheDuration));

        if (healthyInstances.Count == 0)
        {
            return null;
        }

        return PickRoundRobin(serviceName, healthyInstances);
    }

    private ServiceInstance PickRoundRobin(string serviceName, List<ServiceInstance> instances)
    {
        var counter = _roundRobinCounters.AddOrUpdate(
            serviceName,
            0,
            (cachedServiceName, current) =>
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(cachedServiceName);
                return current + 1;
            });
        var index = counter % instances.Count;
        return instances[index];
    }

    private sealed record ServiceInstance(string Address, int Port);

    private sealed record CachedServiceInstances(List<ServiceInstance> Instances, DateTime ExpiresAtUtc);
}
