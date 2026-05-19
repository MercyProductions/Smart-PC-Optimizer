using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Orchestration;

public sealed class ResourceOrchestrationEngine
{
    public IReadOnlyList<AegisResourceOrchestrationDecision> Plan(
        IReadOnlyDictionary<string, double> signals,
        AegisSystemStateSnapshot state,
        IEnumerable<AegisEventEnvelope> events)
    {
        var decisions = new List<AegisResourceOrchestrationDecision>();
        var cpu = Value(signals, "CpuUsagePercent");
        var ram = Value(signals, "RamUsagePercent");
        var disk = Value(signals, "DiskUsagePercent");
        var background = Value(signals, "BackgroundProcessCount");
        var criticalEvents = events.Count(item => item.Priority == AegisEventPriority.Critical);

        if (cpu > 75 || ram > 85 || disk > 90)
        {
            decisions.Add(Decision(AegisResourceDecisionKind.DelayMaintenance, "Resource pressure is high, so maintenance should wait.", "scheduler", "Retry when CPU/RAM/disk pressure is below baseline.", 88, false));
            decisions.Add(Decision(AegisResourceDecisionKind.ThrottleBackgroundWork, "Background maintenance should reduce activity while the user is busy.", "runtime", "Immediate throttling is safe and reversible.", 80, false));
        }

        if (background > 80)
        {
            decisions.Add(Decision(AegisResourceDecisionKind.RecommendUserAction, "Background process count is elevated.", "optimizer", "Suggest process ownership review instead of ending tasks.", 72, true));
        }

        if (criticalEvents > 0)
        {
            decisions.Add(Decision(AegisResourceDecisionKind.CreateSnapshotFirst, "Critical events are present; capture state before repair.", "snapshots", "Create lightweight snapshot before any state-changing workflow.", 92, false));
        }

        if (state.OverallDeviceHealth >= 85 && decisions.Count == 0)
        {
            decisions.Add(Decision(AegisResourceDecisionKind.RunNow, "Device state is healthy enough for scheduled read-only scans.", "scheduler", "Run low-impact scans now; keep cleanup confirmation-gated.", 78, false));
        }

        return decisions.OrderByDescending(item => item.ConfidenceScore).ToList();
    }

    private static AegisResourceOrchestrationDecision Decision(
        AegisResourceDecisionKind kind,
        string reason,
        string module,
        string timing,
        int confidence,
        bool approval)
    {
        return new AegisResourceOrchestrationDecision(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, reason, module, timing, confidence, approval);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
