using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Visualization;

public sealed class AdvancedVisualizationService
{
    public IReadOnlyList<AegisVisualizationArtifact> Build(
        AegisKnowledgeGraph graph,
        IEnumerable<AegisRootCauseChain> chains,
        IEnumerable<AegisTelemetryRecord> telemetry,
        IEnumerable<AegisAnomaly> anomalies)
    {
        var chainList = chains.ToList();
        var telemetryList = telemetry.ToList();
        var anomalyList = anomalies.ToList();

        return
        [
            new AegisVisualizationArtifact(
                "visual.process-relationship-map",
                "Process Relationship Map",
                "Relationship Map",
                "Shows how processes, services, drivers, tasks, hardware, software, and event errors connect.",
                graph.Nodes.Take(12).Select(node => $"{node.Label} ({node.Kind})").ToList(),
                graph.Edges.Take(12).Select(edge => $"{edge.SourceId} -> {edge.TargetId}: {edge.Kind}").ToList(),
                Series("nodes", graph.Nodes.Count, "edges", graph.Edges.Count)),
            new AegisVisualizationArtifact(
                "visual.timeline-analysis",
                "Timeline Analysis",
                "Timeline",
                "Summarizes recent telemetry and root-cause chain density over local history.",
                chainList.Select(chain => chain.Title).Take(8).ToList(),
                telemetryList.Take(8).Select(record => $"{record.CreatedAt:t} {record.Metric}: {record.Value:0.#}{record.Unit}").ToList(),
                Series("telemetryRecords", telemetryList.Count, "chains", chainList.Count)),
            new AegisVisualizationArtifact(
                "visual.resource-heatmap",
                "Resource Heatmap",
                "Heatmap",
                "Highlights metrics currently above baseline or commonly associated with pressure.",
                anomalyList.Select(anomaly => anomaly.Metric).DefaultIfEmpty("No anomalies").ToList(),
                anomalyList.Select(anomaly => $"{anomaly.Metric}: {anomaly.Severity}").ToList(),
                anomalyList.Count == 0 ? Series("normal", 100) : anomalyList.ToDictionary(anomaly => anomaly.Metric, anomaly => Math.Abs(anomaly.CurrentValue - anomaly.BaselineValue))),
            new AegisVisualizationArtifact(
                "visual.startup-dependency-tree",
                "Startup Dependency Tree",
                "Dependency Tree",
                "Connects startup entries, logon tasks, disk pressure, and startup slowdown chains.",
                graph.Nodes.Where(node => node.Kind is AegisGraphNodeKind.StartupEntry or AegisGraphNodeKind.ScheduledTask).Select(node => node.Label).ToList(),
                graph.Edges.Where(edge => edge.Kind is AegisGraphEdgeKind.LaunchedBy or AegisGraphEdgeKind.Triggers).Select(edge => $"{edge.SourceId} -> {edge.TargetId}").ToList(),
                Series("startupNodes", graph.Nodes.Count(node => node.Kind == AegisGraphNodeKind.StartupEntry), "logonEdges", graph.Edges.Count(edge => edge.Kind == AegisGraphEdgeKind.LaunchedBy))),
            new AegisVisualizationArtifact(
                "visual.health-trend-graph",
                "Health Trend Graph",
                "Trend Graph",
                "Shows weighted health trend inputs from recent telemetry and predictive chains.",
                telemetryList.Take(16).Select(record => record.Metric).Distinct().Take(8).ToList(),
                chainList.Select(chain => $"{chain.Title}: impact {chain.ImpactScore}").ToList(),
                chainList.Count == 0 ? Series("score", 100) : chainList.ToDictionary(chain => chain.Title, chain => (double)chain.ImpactScore))
        ];
    }

    private static IReadOnlyDictionary<string, double> Series(string key, double value)
    {
        return new Dictionary<string, double> { [key] = value };
    }

    private static IReadOnlyDictionary<string, double> Series(string key1, double value1, string key2, double value2)
    {
        return new Dictionary<string, double> { [key1] = value1, [key2] = value2 };
    }
}
