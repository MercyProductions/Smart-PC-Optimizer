using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Baselines;

public sealed class PerformanceBaselineService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PerformanceBaselineService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string BaselineFile => Path.Combine(_paths.Intelligence, "performance-baselines.json");

    public async Task<IReadOnlyList<AegisPerformanceBaseline>> LoadOrCreateAsync(IReadOnlyDictionary<string, double> currentSignals, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var baselines = await _store.ReadAsync<List<AegisPerformanceBaseline>>(BaselineFile, cancellationToken);
        if (baselines is { Count: > 0 })
        {
            return baselines;
        }

        baselines =
        [
            Baseline("CpuUsagePercent", Pick(currentSignals, "CpuUsagePercent", 18), "%", 80, 140),
            Baseline("RamUsagePercent", Pick(currentSignals, "RamUsagePercent", 45), "%", 55, 90),
            Baseline("DiskUsagePercent", Pick(currentSignals, "DiskUsagePercent", 20), "%", 100, 160),
            Baseline("GpuTemperatureCelsius", Pick(currentSignals, "GpuTemperatureCelsius", 62), "C", 35, 55),
            Baseline("CpuTemperatureCelsius", Pick(currentSignals, "CpuTemperatureCelsius", 58), "C", 35, 55),
            Baseline("BootTimeSeconds", Pick(currentSignals, "BootTimeSeconds", 32), "seconds", 35, 75),
            Baseline("BackgroundProcessCount", Pick(currentSignals, "BackgroundProcessCount", 55), "count", 35, 70)
        ];

        await _store.WriteAsync(BaselineFile, baselines, cancellationToken);
        return baselines;
    }

    public async Task SaveAsync(IEnumerable<AegisPerformanceBaseline> baselines, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        await _store.WriteAsync(BaselineFile, baselines.ToList(), cancellationToken);
    }

    public IReadOnlyList<AegisAnomaly> DetectAnomalies(IReadOnlyDictionary<string, double> currentSignals, IEnumerable<AegisPerformanceBaseline> baselines)
    {
        var anomalies = new List<AegisAnomaly>();
        foreach (var baseline in baselines)
        {
            if (!currentSignals.TryGetValue(baseline.Metric, out var current) || baseline.NormalValue <= 0)
            {
                continue;
            }

            var deviationPercent = ((current - baseline.NormalValue) / baseline.NormalValue) * 100;
            if (deviationPercent < baseline.WarningDeviationPercent)
            {
                continue;
            }

            var severity = deviationPercent >= baseline.CriticalDeviationPercent ? "Critical" : "Warning";
            anomalies.Add(new AegisAnomaly(
                baseline.Metric,
                current,
                baseline.NormalValue,
                baseline.Unit,
                severity,
                $"{baseline.Metric} is {deviationPercent:0.#}% above the learned normal baseline.",
                SuggestedAction(baseline.Metric)));
        }

        return anomalies.OrderByDescending(item => item.Severity == "Critical").ThenBy(item => item.Metric).ToList();
    }

    public IReadOnlyList<AegisPerformanceBaseline> BlendSample(IReadOnlyDictionary<string, double> currentSignals, IEnumerable<AegisPerformanceBaseline> baselines)
    {
        return baselines.Select(baseline =>
        {
            if (!currentSignals.TryGetValue(baseline.Metric, out var current) || current <= 0)
            {
                return baseline;
            }

            var blended = baseline.NormalValue * 0.9 + current * 0.1;
            return baseline with { NormalValue = Math.Round(blended, 2), LastUpdated = DateTimeOffset.Now };
        }).ToList();
    }

    private static AegisPerformanceBaseline Baseline(string metric, double normal, string unit, double warning, double critical)
    {
        return new AegisPerformanceBaseline(metric, normal, unit, warning, critical, DateTimeOffset.Now);
    }

    private static double Pick(IReadOnlyDictionary<string, double> signals, string metric, double fallback)
    {
        return signals.TryGetValue(metric, out var value) && value > 0 ? value : fallback;
    }

    private static string SuggestedAction(string metric)
    {
        if (metric.Contains("Ram", StringComparison.OrdinalIgnoreCase)) return "Open memory workflow and compare process owners with the knowledge graph.";
        if (metric.Contains("Cpu", StringComparison.OrdinalIgnoreCase)) return "Run high idle CPU workflow before ending processes.";
        if (metric.Contains("Disk", StringComparison.OrdinalIgnoreCase)) return "Check disk saturation timeline and startup origins before cleanup.";
        if (metric.Contains("Temperature", StringComparison.OrdinalIgnoreCase)) return "Run thermal audit and pause performance optimization.";
        if (metric.Contains("Boot", StringComparison.OrdinalIgnoreCase)) return "Run startup dependency tree and delayed-launch simulation.";
        return "Review the related root-cause chain before taking action.";
    }
}
