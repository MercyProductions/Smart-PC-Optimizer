using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Insights;

public sealed class InsightEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public InsightEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string InsightsFile => Path.Combine(_paths.Insights, "device-insights.json");

    public async Task<IReadOnlyList<AegisDeviceInsight>> GenerateAsync(
        AegisUnifiedDeviceModel model,
        IEnumerable<AegisContinuousAnalysisSignal> analysis,
        AegisStabilityAnalytics stability,
        IReadOnlyList<AegisTelemetryRecord> telemetry,
        IEnumerable<AegisStorageIntelligenceFinding> storageFindings,
        IEnumerable<AegisEnvironmentSignal> environment,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var insights = new List<AegisDeviceInsight>();
        AddBootInsight(insights, telemetry, analysis);
        AddMemoryInsight(insights, model, telemetry);
        AddStorageInsight(insights, telemetry, storageFindings);
        AddGamingInsight(insights, model, environment);
        AddThermalInsight(insights, environment);
        AddStabilityInsight(insights, stability);
        AddSecurityInsight(insights, model);

        if (insights.Count == 0)
        {
            insights.Add(Insight(AegisInsightKind.General, "Device model is stable", "Aegis has not found a high-value correlation that needs attention.", "No severe continuous-analysis signals or stability clusters are currently active.", "Continue passive monitoring.", 20, 72, true));
        }

        var filtered = insights
            .GroupBy(item => $"{item.Kind}.{item.Title}", StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderByDescending(item => item.ImpactScore)
            .ThenByDescending(item => item.ConfidenceScore)
            .Take(80)
            .ToList();

        await _store.WriteAsync(InsightsFile, filtered, cancellationToken);
        return filtered;
    }

    private static void AddBootInsight(List<AegisDeviceInsight> insights, IReadOnlyList<AegisTelemetryRecord> telemetry, IEnumerable<AegisContinuousAnalysisSignal> analysis)
    {
        var trend = PercentTrend(telemetry, "BootTimeSeconds");
        if (trend > 10 || analysis.Any(item => item.Metric.Equals("BootTimeSeconds", StringComparison.OrdinalIgnoreCase)))
        {
            insights.Add(Insight(
                AegisInsightKind.BootRegression,
                $"Boot time increased {Math.Max(trend, 10):0.#}%",
                "Aegis sees startup responsiveness drifting upward in local history.",
                "BootTimeSeconds and startup slowdown signals are trending worse.",
                "Open Startup Audit and review recent startup/task changes before disabling anything.",
                74,
                78,
                false));
        }
    }

    private static void AddMemoryInsight(List<AegisDeviceInsight> insights, AegisUnifiedDeviceModel model, IReadOnlyList<AegisTelemetryRecord> telemetry)
    {
        var ram = Latest(telemetry, "RamUsagePercent");
        var heavy = model.Components
            .Where(component => component.Kind == AegisDeviceComponentKind.Process)
            .OrderBy(component => component.HealthScore)
            .FirstOrDefault();

        if (ram > 80 || heavy?.HealthScore < 75)
        {
            insights.Add(Insight(
                AegisInsightKind.MemoryPressure,
                "Memory pressure has a likely process owner",
                heavy is null ? "RAM usage is high compared with local passive telemetry." : $"{heavy.Name} is one of the heaviest observed processes.",
                $"Latest RAM estimate: {ram:0.#}%. Process evidence: {heavy?.Properties.GetValueOrDefault("workingSetBytes", "unknown") ?? "unknown"}.",
                "Use the process view to inspect, ignore, or confirm any action. Do not auto-end processes.",
                70,
                75,
                false));
        }
    }

    private static void AddStorageInsight(List<AegisDeviceInsight> insights, IReadOnlyList<AegisTelemetryRecord> telemetry, IEnumerable<AegisStorageIntelligenceFinding> storageFindings)
    {
        var latestFree = Latest(telemetry, "DiskFreePercent");
        var trend = PercentTrend(telemetry, "DiskFreePercent");
        if (latestFree < 18 || trend < -5)
        {
            var dailyDrop = Math.Max(0.3, Math.Abs(trend) / 7);
            var days = latestFree <= 0 ? 0 : Math.Clamp((int)Math.Round((latestFree - 8) / dailyDrop), 1, 90);
            insights.Add(Insight(
                AegisInsightKind.StorageForecast,
                $"Storage pressure forecast: review within {days} days",
                "The free-space trend suggests storage could become operationally annoying soon.",
                $"Free space is {latestFree:0.#}% with {storageFindings.Count()} storage intelligence findings.",
                "Generate the Storage Cleanup report and review safe cache categories only.",
                78,
                76,
                false));
        }
    }

    private static void AddGamingInsight(List<AegisDeviceInsight> insights, AegisUnifiedDeviceModel model, IEnumerable<AegisEnvironmentSignal> environment)
    {
        var overlay = model.Components.FirstOrDefault(component => component.Properties.TryGetValue("workingSetBytes", out _) && component.Name.Contains("overlay", StringComparison.OrdinalIgnoreCase));
        var externalDisplay = environment.Any(item => item.Kind == AegisEnvironmentSignalKind.ExternalDisplay && !item.Status.Contains("No external", StringComparison.OrdinalIgnoreCase));
        if (overlay is not null || externalDisplay)
        {
            insights.Add(Insight(
                AegisInsightKind.GamingDegradation,
                "Gaming workload may be sensitive to background display or overlay load",
                "Aegis found display or process context that can affect frame pacing.",
                overlay is null ? "External display hint is active." : $"{overlay.Name} is running during gaming-oriented analysis.",
                "Use Gaming profile preview and keep every closure user-approved and reversible.",
                62,
                64,
                false));
        }
    }

    private static void AddThermalInsight(List<AegisDeviceInsight> insights, IEnumerable<AegisEnvironmentSignal> environment)
    {
        var thermal = environment.FirstOrDefault(item => item.Kind == AegisEnvironmentSignalKind.ThermalLoad && !item.Status.Contains("No thermal", StringComparison.OrdinalIgnoreCase));
        if (thermal is not null)
        {
            insights.Add(Insight(AegisInsightKind.ThermalRisk, "Thermal state should shape automation", thermal.Status, thermal.Evidence, thermal.BehaviorAdjustment, 73, thermal.ConfidenceScore, false));
        }
    }

    private static void AddStabilityInsight(List<AegisDeviceInsight> insights, AegisStabilityAnalytics stability)
    {
        var cluster = stability.Clusters.OrderByDescending(item => item.ConfidenceScore).FirstOrDefault();
        if (cluster is not null)
        {
            insights.Add(Insight(
                AegisInsightKind.General,
                cluster.Title,
                "Recent stability data forms a recognizable failure cluster.",
                cluster.Pattern,
                $"Run diagnostics around: {cluster.LikelyCause}.",
                82,
                cluster.ConfidenceScore,
                false));
        }
    }

    private static void AddSecurityInsight(List<AegisDeviceInsight> insights, AegisUnifiedDeviceModel model)
    {
        var security = model.Components.FirstOrDefault(component => component.Kind == AegisDeviceComponentKind.SecurityState && component.HealthScore < 75);
        if (security is not null)
        {
            insights.Add(Insight(AegisInsightKind.SecurityDrift, "Security posture needs attention", security.Status, security.Properties.GetValueOrDefault("warningSignals", "Security warning signal present."), "Open Diagnostics and validate Defender, Firewall, and Update status.", 86, 82, false));
        }
    }

    private static AegisDeviceInsight Insight(AegisInsightKind kind, string title, string plainEnglish, string evidence, string action, int impact, int confidence, bool noiseFiltered)
    {
        return new AegisDeviceInsight(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, title, plainEnglish, evidence, action, Math.Clamp(impact, 0, 100), Math.Clamp(confidence, 0, 100), noiseFiltered);
    }

    private static double Latest(IEnumerable<AegisTelemetryRecord> telemetry, string metric)
    {
        return telemetry.FirstOrDefault(item => item.Metric.Equals(metric, StringComparison.OrdinalIgnoreCase))?.Value ?? 0;
    }

    private static double PercentTrend(IEnumerable<AegisTelemetryRecord> telemetry, string metric)
    {
        var points = telemetry.Where(item => item.Metric.Equals(metric, StringComparison.OrdinalIgnoreCase)).OrderBy(item => item.CreatedAt).TakeLast(50).ToList();
        if (points.Count < 4)
        {
            return 0;
        }

        var first = points.Take(Math.Max(1, points.Count / 3)).Average(item => item.Value);
        var last = points.TakeLast(Math.Max(1, points.Count / 3)).Average(item => item.Value);
        return Math.Abs(first) < 0.01 ? 0 : (last - first) / Math.Abs(first) * 100;
    }
}
