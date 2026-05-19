using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Analysis;

public sealed class ContinuousSystemAnalysisEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public ContinuousSystemAnalysisEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string AnalysisFile => Path.Combine(_paths.Analysis, "continuous-analysis.json");

    public async Task<IReadOnlyList<AegisContinuousAnalysisSignal>> AnalyzeAsync(
        IReadOnlyList<AegisTelemetryRecord> telemetry,
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisAnomaly> anomalies,
        IEnumerable<AegisEnvironmentSignal> environment,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var results = new List<AegisContinuousAnalysisSignal>
        {
            Signal(AegisAnalysisFindingKind.LowOverheadMonitoring, "monitoring", "Passive telemetry is active.", $"{telemetry.Count} recent local telemetry records are available.", "Continue sampling at low priority.", 20)
        };

        results.AddRange(anomalies.Select(anomaly => Signal(
            AegisAnalysisFindingKind.BackgroundAnomaly,
            anomaly.Metric,
            $"{anomaly.Metric} is outside its local baseline.",
            anomaly.Explanation,
            anomaly.SuggestedAction,
            anomaly.Severity.Equals("Critical", StringComparison.OrdinalIgnoreCase) ? 88 : 66)));

        AddTrend(results, telemetry, "BootTimeSeconds", "Boot time trend", "Boot responsiveness is drifting from earlier local samples.");
        AddTrend(results, telemetry, "RamUsagePercent", "Memory pressure trend", "Idle memory pressure has changed across local samples.");
        AddTrend(results, telemetry, "DiskFreePercent", "Storage free-space trend", "Available storage is changing across local samples.");

        if (Value(signals, "DiskFreePercent") < 15)
        {
            results.Add(Signal(AegisAnalysisFindingKind.PredictiveWarning, "DiskFreePercent", "Storage pressure is approaching an operational limit.", $"Free space is {Value(signals, "DiskFreePercent"):0.#}%.", "Generate storage cleanup report and review large safe candidates.", 78));
        }

        if (Value(signals, "RamUsagePercent") > 85)
        {
            results.Add(Signal(AegisAnalysisFindingKind.Degradation, "RamUsagePercent", "High memory pressure can degrade responsiveness.", $"Estimated RAM usage is {Value(signals, "RamUsagePercent"):0.#}%.", "Delay maintenance and inspect high-memory processes.", 82));
        }

        if (environment.Any(item => item.Kind == AegisEnvironmentSignalKind.PowerSource && item.Status.Contains("Battery", StringComparison.OrdinalIgnoreCase)))
        {
            results.Add(Signal(AegisAnalysisFindingKind.Trend, "PowerSource", "Device is currently battery-constrained.", "Background automation should use conservative timing.", "Switch to battery-aware monitoring sensitivity.", 48));
        }

        var merged = results
            .GroupBy(item => $"{item.Kind}.{item.Metric}.{item.Summary}", StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderByDescending(item => item.SeverityScore)
            .ThenBy(item => item.Metric)
            .Take(120)
            .ToList();

        await _store.WriteAsync(AnalysisFile, merged, cancellationToken);
        return merged;
    }

    private static void AddTrend(List<AegisContinuousAnalysisSignal> results, IReadOnlyList<AegisTelemetryRecord> telemetry, string metric, string title, string summary)
    {
        var points = telemetry
            .Where(record => record.Metric.Equals(metric, StringComparison.OrdinalIgnoreCase))
            .OrderBy(record => record.CreatedAt)
            .TakeLast(40)
            .ToList();

        if (points.Count < 4)
        {
            return;
        }

        var first = points.Take(Math.Max(1, points.Count / 3)).Average(item => item.Value);
        var last = points.TakeLast(Math.Max(1, points.Count / 3)).Average(item => item.Value);
        if (Math.Abs(first) < 0.01)
        {
            return;
        }

        var delta = (last - first) / Math.Abs(first) * 100;
        if (Math.Abs(delta) < 8)
        {
            return;
        }

        results.Add(Signal(AegisAnalysisFindingKind.Trend, metric, title, $"{summary} Change: {delta:0.#}%.", delta > 0 ? "Review related startup, process, storage, and environment context." : "Trend is improving; keep current behavior.", Math.Clamp((int)Math.Abs(delta) + 35, 35, 90)));
    }

    private static AegisContinuousAnalysisSignal Signal(AegisAnalysisFindingKind kind, string metric, string summary, string evidence, string prediction, int severity)
    {
        return new AegisContinuousAnalysisSignal(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, metric, summary, evidence, prediction, Math.Clamp(severity, 0, 100), true);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
