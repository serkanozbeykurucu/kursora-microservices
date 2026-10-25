using System.Text;
using System.Text.Json;
using Consul;
using Microsoft.Extensions.Configuration;

namespace Kursora.Api.Common.Configuration;

public class ConsulKeyValueConfigurationProvider : ConfigurationProvider, IDisposable
{
    private readonly ConsulKeyValueConfigurationSource _source;
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private Task? _watchTask;
    private ulong _lastModifyIndex;
    private bool _disposed;

    public ConsulKeyValueConfigurationProvider(ConsulKeyValueConfigurationSource source)
    {
        _source = source;
    }

    public override void Load()
    {
        LoadAsync(_cancellationTokenSource.Token).GetAwaiter().GetResult();

        if (_watchTask is null)
        {
            _watchTask = Task.Run(() => WatchAsync(_cancellationTokenSource.Token), _cancellationTokenSource.Token);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
        _disposed = true;
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var consulClient = CreateConsulClient();
            var queryResult = await consulClient.KV.Get(_source.Key, cancellationToken);
            ApplyQueryResult(queryResult);
        }
        catch (Exception) when (_source.Optional)
        {
            Data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private async Task WatchAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var consulClient = CreateConsulClient();
                var queryOptions = new QueryOptions
                {
                    WaitIndex = _lastModifyIndex,
                    WaitTime = TimeSpan.FromMinutes(5)
                };

                var queryResult = await consulClient.KV.Get(_source.Key, queryOptions, cancellationToken);
                if (queryResult.LastIndex == _lastModifyIndex)
                {
                    continue;
                }

                ApplyQueryResult(queryResult);
                OnReload();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception) when (_source.Optional)
            {
                try
                {
                    await Task.Delay(_source.PollInterval, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }

    private void ApplyQueryResult(QueryResult<KVPair> queryResult)
    {
        _lastModifyIndex = queryResult.LastIndex;

        if (queryResult.Response?.Value is null || queryResult.Response.Value.Length == 0)
        {
            Data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            return;
        }

        var json = Encoding.UTF8.GetString(queryResult.Response.Value);
        Data = FlattenJson(json);
    }

    private ConsulClient CreateConsulClient()
    {
        return new ConsulClient(consulConfig =>
        {
            consulConfig.Address = new Uri(_source.ConsulAddress);
        });
    }

    private static Dictionary<string, string?> FlattenJson(string json)
    {
        var flattened = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        using var document = JsonDocument.Parse(json);
        FlattenElement(document.RootElement, prefix: null, flattened);

        return flattened;
    }

    private static void FlattenElement(JsonElement element, string? prefix, Dictionary<string, string?> flattened)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    var propertyPath = string.IsNullOrEmpty(prefix)
                        ? property.Name
                        : $"{prefix}:{property.Name}";
                    FlattenElement(property.Value, propertyPath, flattened);
                }

                break;

            case JsonValueKind.Array:
                var arrayIndex = 0;
                foreach (var arrayItem in element.EnumerateArray())
                {
                    var arrayPath = $"{prefix}:{arrayIndex}";
                    FlattenElement(arrayItem, arrayPath, flattened);
                    arrayIndex++;
                }

                break;

            case JsonValueKind.String:
                flattened[prefix!] = element.GetString();
                break;

            case JsonValueKind.Number:
            case JsonValueKind.True:
            case JsonValueKind.False:
                flattened[prefix!] = element.GetRawText();
                break;

            case JsonValueKind.Null:
                flattened[prefix!] = null;
                break;
        }
    }
}
