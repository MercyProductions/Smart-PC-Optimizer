using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Telemetry;

public sealed class UnifiedTelemetryEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public UnifiedTelemetryEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string TelemetryFile => Path.Combine(_paths.Telemetry, "telemetry-history.json");

    public async Task AddAsync(AegisTelemetryRecord record, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var records = (await LoadAsync(5000, cancellationToken)).ToList();
        records.Insert(0, record);
        await _store.WriteAsync(TelemetryFile, records.Take(5000).ToList(), cancellationToken);
    }

    public async Task<IReadOnlyList<AegisTelemetryRecord>> LoadAsync(int count = 500, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var records = await _store.ReadAsync<List<AegisTelemetryRecord>>(TelemetryFile, cancellationToken) ?? [];
        return records.Take(count).ToList();
    }

    public async Task SeedSnapshotAsync(string sourceModuleId, IReadOnlyDictionary<string, double> metrics, CancellationToken cancellationToken = default)
    {
        foreach (var metric in metrics)
        {
            await AddAsync(new AegisTelemetryRecord(
                Guid.NewGuid().ToString("N"),
                DateTimeOffset.Now,
                Classify(metric.Key),
                sourceModuleId,
                metric.Key,
                metric.Value,
                UnitFor(metric.Key),
                new Dictionary<string, string> { ["scope"] = "local-only" }),
                cancellationToken);
        }
    }

    private static AegisTelemetryKind Classify(string metric)
    {
        var normalized = metric.ToLowerInvariant();
        if (normalized.Contains("thermal") || normalized.Contains("temp")) return AegisTelemetryKind.Thermal;
        if (normalized.Contains("error")) return AegisTelemetryKind.Error;
        if (normalized.Contains("battery")) return AegisTelemetryKind.Battery;
        if (normalized.Contains("network")) return AegisTelemetryKind.Network;
        if (normalized.Contains("driver")) return AegisTelemetryKind.Driver;
        if (normalized.Contains("startup")) return AegisTelemetryKind.Startup;
        return AegisTelemetryKind.Performance;
    }

    private static string UnitFor(string metric)
    {
        var normalized = metric.ToLowerInvariant();
        if (normalized.Contains("percent") || normalized.Contains("score")) return "%";
        if (normalized.Contains("bytes")) return "bytes";
        if (normalized.Contains("temp")) return "C";
        return "count";
    }
}
