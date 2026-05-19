using AegisSmartOptimizer.Core.Contracts;

namespace AegisSmartOptimizer.Core.Visualization;

public sealed class VisualizationService
{
    public IReadOnlyList<VisualSeries> BuildResourceTimelines(IEnumerable<StructuredLogEntry> logs)
    {
        var points = logs
            .Where(l => l.Kind == LogKind.Performance)
            .OrderBy(l => l.CreatedAt)
            .Select((log, index) => new VisualPoint(log.CreatedAt, index + 1, log.Message))
            .ToList();

        return [new VisualSeries("Performance events", "events", points)];
    }

    public VisualSeries BuildHealthScoreEvolution(IEnumerable<OperationsSnapshot> snapshots)
    {
        var points = snapshots
            .OrderBy(s => s.CreatedAt)
            .Select(s => new VisualPoint(s.CreatedAt, s.OverallScore, s.Mode.ToString()))
            .ToList();

        return new VisualSeries("Health score evolution", "score", points);
    }

    public IReadOnlyList<HeatmapCell> BuildAgentHeatmap(OperationsSnapshot snapshot)
    {
        return snapshot.AgentResults
            .Select(result => new HeatmapCell(result.AgentName, snapshot.Mode.ToString(), 100 - result.Score, $"{result.Findings.Count} finding(s), score {result.Score}"))
            .ToList();
    }

    public IReadOnlyList<HeatmapCell> BuildProcessActivityMap(IReadOnlyDictionary<string, double> processSignals)
    {
        return processSignals
            .OrderByDescending(signal => signal.Value)
            .Take(40)
            .Select(signal => new HeatmapCell("Process", signal.Key, signal.Value, $"{signal.Key}: {signal.Value:0.##}"))
            .ToList();
    }
}
