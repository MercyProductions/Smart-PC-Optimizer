using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Visualization;

public sealed class AdvancedVisualizationSystemService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AdvancedVisualizationSystemService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string VisualSystemsFile => Path.Combine(_paths.Visualizations, "advanced-visualization-systems.json");

    public async Task<IReadOnlyList<AegisVisualizationSystem>> BuildAsync(
        AegisUnifiedDeviceModel model,
        IEnumerable<AegisDeviceInsight> insights,
        AegisStabilityAnalytics stability,
        IEnumerable<AegisTelemetryRecord> telemetry,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var telemetryList = telemetry.ToList();
        var insightList = insights.ToList();
        var visuals = new List<AegisVisualizationSystem>
        {
            Visual(AegisVisualizationSystemKind.PerformanceTimeline, "Performance Timeline", "Tracks CPU, RAM, disk, boot, and thermal metrics across local passive history.", ["telemetry-history"], MetricSeries(telemetryList, "RamUsagePercent", "DiskUsagePercent", "BootTimeSeconds"), "Pan and compare recent buckets."),
            Visual(AegisVisualizationSystemKind.InteractiveGraph, "Device Relationship Graph", "Connects hardware, drivers, services, processes, startup entries, applications, tasks, storage, network, and security.", ["unified-device-model"], new Dictionary<string, double> { ["components"] = model.Components.Count, ["constraints"] = model.ActiveConstraints.Count }, "Select a component to view relationships and evidence."),
            Visual(AegisVisualizationSystemKind.DependencyTree, "Startup and Service Dependency Tree", "Shows startup and service relationships that can shape boot and reliability.", ["device-model", "scheduled-tasks"], CountByKind(model, AegisDeviceComponentKind.StartupEntry, AegisDeviceComponentKind.Service, AegisDeviceComponentKind.ScheduledTask), "Expand dependency groups and inspect safe recommendations."),
            Visual(AegisVisualizationSystemKind.HealthMap, "Health Map", "Maps component health, active constraints, insights, and stability clusters.", ["device-model", "insights", "stability"], new Dictionary<string, double> { ["health"] = model.HolisticHealthScore, ["insights"] = insightList.Count, ["clusters"] = stability.Clusters.Count }, "Filter by component kind and severity."),
            Visual(AegisVisualizationSystemKind.HistoricalComparison, "Historical Comparison", "Compares recent passive telemetry against earlier local samples.", ["telemetry-history"], HistoricalSeries(telemetryList), "Compare first and latest local samples."),
            Visual(AegisVisualizationSystemKind.ResourceFlow, "Resource Flow View", "Summarizes how process, storage, startup, thermal, and network pressure move through the device.", ["device-model", "analysis"], CountByKind(model, AegisDeviceComponentKind.Process, AegisDeviceComponentKind.StorageState, AegisDeviceComponentKind.ThermalState), "Trace pressure from source component to recommendation.")
        };

        await _store.WriteAsync(VisualSystemsFile, visuals, cancellationToken);
        return visuals;
    }

    private static AegisVisualizationSystem Visual(AegisVisualizationSystemKind kind, string title, string summary, IReadOnlyList<string> sources, IReadOnlyDictionary<string, double> series, string interaction)
    {
        return new AegisVisualizationSystem($"visual-system.{kind.ToString().ToLowerInvariant()}", kind, title, summary, sources, series, interaction);
    }

    private static IReadOnlyDictionary<string, double> MetricSeries(IEnumerable<AegisTelemetryRecord> telemetry, params string[] metrics)
    {
        return metrics.ToDictionary(metric => metric, metric => telemetry.FirstOrDefault(item => item.Metric.Equals(metric, StringComparison.OrdinalIgnoreCase))?.Value ?? 0, StringComparer.OrdinalIgnoreCase);
    }

    private static IReadOnlyDictionary<string, double> CountByKind(AegisUnifiedDeviceModel model, params AegisDeviceComponentKind[] kinds)
    {
        return kinds.ToDictionary(kind => kind.ToString(), kind => (double)model.Components.Count(component => component.Kind == kind));
    }

    private static IReadOnlyDictionary<string, double> HistoricalSeries(IReadOnlyList<AegisTelemetryRecord> telemetry)
    {
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var metric in new[] { "RamUsagePercent", "DiskFreePercent", "BootTimeSeconds", "BackgroundProcessCount" })
        {
            var points = telemetry.Where(item => item.Metric.Equals(metric, StringComparison.OrdinalIgnoreCase)).OrderBy(item => item.CreatedAt).ToList();
            if (points.Count == 0)
            {
                result[metric] = 0;
                continue;
            }

            result[$"{metric}.first"] = points.First().Value;
            result[$"{metric}.latest"] = points.Last().Value;
        }

        return result;
    }
}
