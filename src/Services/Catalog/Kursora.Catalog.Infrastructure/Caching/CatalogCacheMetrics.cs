using System.Diagnostics.Metrics;

namespace Kursora.Catalog.Infrastructure.Caching;

public sealed class CatalogCacheMetrics
{
    public const string MeterName = "Kursora.Catalog";

    private readonly Counter<long> _hits;
    private readonly Counter<long> _misses;

    public CatalogCacheMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _hits = meter.CreateCounter<long>("kursora.catalog.cache.hits");
        _misses = meter.CreateCounter<long>("kursora.catalog.cache.misses");
    }

    public void RecordHit()
    {
        _hits.Add(1);
    }

    public void RecordMiss()
    {
        _misses.Add(1);
    }
}
