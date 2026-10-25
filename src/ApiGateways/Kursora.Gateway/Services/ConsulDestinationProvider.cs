using Consul;
using Yarp.ReverseProxy.Configuration;
using YarpClusterConfig = Yarp.ReverseProxy.Configuration.ClusterConfig;
using YarpDestinationConfig = Yarp.ReverseProxy.Configuration.DestinationConfig;
using YarpHealthCheckConfig = Yarp.ReverseProxy.Configuration.HealthCheckConfig;
using YarpPassiveHealthCheckConfig = Yarp.ReverseProxy.Configuration.PassiveHealthCheckConfig;
using YarpRouteConfig = Yarp.ReverseProxy.Configuration.RouteConfig;
using YarpRouteMatch = Yarp.ReverseProxy.Configuration.RouteMatch;

namespace Kursora.Gateway.Services;

public class ConsulDestinationProvider : BackgroundService
{
    private static readonly string[] _clusterServiceNames =
    [
        "identity-service",
        "catalog-service",
        "ordering-service",
        "review-service",
        "notification-service"
    ];

    private readonly IConsulClient _consulClient;
    private readonly InMemoryConfigProvider _proxyConfigProvider;
    private readonly ILogger<ConsulDestinationProvider> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(5);

    public ConsulDestinationProvider(IConsulClient consulClient, InMemoryConfigProvider proxyConfigProvider, ILogger<ConsulDestinationProvider> logger)
    {
        _consulClient = consulClient;
        _proxyConfigProvider = proxyConfigProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RefreshDestinationsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception refreshException)
            {
                _logger.LogWarning(refreshException, "Failed to refresh YARP destinations from Consul.");
            }

            try
            {
                await Task.Delay(_pollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task RefreshDestinationsAsync(CancellationToken cancellationToken)
    {
        var routes = BuildStaticRoutes();
        var clusters = new List<YarpClusterConfig>();

        foreach (var serviceName in _clusterServiceNames)
        {
            var cluster = await BuildClusterAsync(serviceName, cancellationToken);
            clusters.Add(cluster);
        }

        _proxyConfigProvider.Update(routes, clusters);
    }

    private async Task<YarpClusterConfig> BuildClusterAsync(string serviceName, CancellationToken cancellationToken)
    {
        var queryResult = await _consulClient.Health.Service(serviceName, tag: null, passingOnly: true, cancellationToken);
        var destinations = new Dictionary<string, YarpDestinationConfig>(StringComparer.OrdinalIgnoreCase);

        foreach (var serviceEntry in queryResult.Response)
        {
            var instanceAddress = serviceEntry.Service.Address;
            var instancePort = serviceEntry.Service.Port;
            if (string.IsNullOrWhiteSpace(instanceAddress) || instancePort <= 0)
            {
                continue;
            }

            destinations[serviceEntry.Service.ID] = new YarpDestinationConfig
            {
                Address = $"http://{instanceAddress}:{instancePort}"
            };
        }

        return new YarpClusterConfig
        {
            ClusterId = serviceName,
            LoadBalancingPolicy = "RoundRobin",
            HealthCheck = new YarpHealthCheckConfig
            {
                Passive = new YarpPassiveHealthCheckConfig
                {
                    Enabled = true,
                    Policy = "TransportFailureRejection",
                    ReactivationPeriod = TimeSpan.FromSeconds(30)
                }
            },
            Destinations = destinations
        };
    }

    private static List<YarpRouteConfig> BuildStaticRoutes()
    {
        return
        [
            CreateRoute("identity-route", "identity-service", "/identity/{**catch-all}", "/identity"),
            CreateRoute("catalog-route", "catalog-service", "/catalog/{**catch-all}", "/catalog"),
            CreateRoute("ordering-route", "ordering-service", "/ordering/{**catch-all}", "/ordering"),
            CreateRoute("reviews-route", "review-service", "/reviews/{**catch-all}", "/reviews"),
            CreateRoute("notifications-route", "notification-service", "/notifications/{**catch-all}", "/notifications")
        ];
    }

    private static YarpRouteConfig CreateRoute(string routeId, string clusterId, string path, string pathRemovePrefix)
    {
        return new YarpRouteConfig
        {
            RouteId = routeId,
            ClusterId = clusterId,
            Match = new YarpRouteMatch
            {
                Path = path
            },
            Transforms =
            [
                new Dictionary<string, string>
                {
                    ["PathRemovePrefix"] = pathRemovePrefix
                }
            ]
        };
    }
}
