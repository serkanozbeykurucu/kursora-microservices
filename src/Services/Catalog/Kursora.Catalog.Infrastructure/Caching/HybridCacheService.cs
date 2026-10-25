using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Settings;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace Kursora.Catalog.Infrastructure.Caching;

public class HybridCacheService : ICacheService
{
    private readonly HybridCache _hybridCache;
    private readonly CatalogCacheMetrics _cacheMetrics;
    private readonly IOptionsMonitor<CatalogDemoSettings> _catalogDemoSettings;

    public HybridCacheService(
        HybridCache hybridCache,
        CatalogCacheMetrics cacheMetrics,
        IOptionsMonitor<CatalogDemoSettings> catalogDemoSettings)
    {
        _hybridCache = hybridCache;
        _cacheMetrics = cacheMetrics;
        _catalogDemoSettings = catalogDemoSettings;
    }

    public async Task<T> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan expiration, List<string> tags, CancellationToken cancellationToken = default)
    {
        var wasMiss = false;
        var entryOptions = new HybridCacheEntryOptions
        {
            Expiration = expiration
        };

        var cachedValue = await _hybridCache.GetOrCreateAsync(
            key,
            async factoryCancellationToken =>
            {
                wasMiss = true;
                var slowQueryMs = _catalogDemoSettings.CurrentValue.SlowQueryMs;
                if (slowQueryMs > 0)
                {
                    await Task.Delay(slowQueryMs, factoryCancellationToken);
                }

                return await factory(factoryCancellationToken);
            },
            entryOptions,
            tags,
            cancellationToken);

        if (wasMiss)
        {
            _cacheMetrics.RecordMiss();
        }
        else
        {
            _cacheMetrics.RecordHit();
        }

        return cachedValue;
    }

    public async Task RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        await _hybridCache.RemoveByTagAsync(tag, cancellationToken);
    }
}
