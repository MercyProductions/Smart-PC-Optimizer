using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Automation;

public sealed class AutonomousMaintenanceEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AutonomousMaintenanceEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string DecisionsFile => Path.Combine(_paths.Automation, "autonomous-maintenance-decisions.json");

    public async Task<IReadOnlyList<AegisAutonomousMaintenanceDecision>> PlanAsync(
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisWorkloadSignal> workloads,
        IEnumerable<AegisBehaviorInsight> behaviorInsights,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var workloadList = workloads.ToList();
        var insights = behaviorInsights.ToList();
        var decisions = new List<AegisAutonomousMaintenanceDecision>();

        if (workloadList.Any(IsSensitiveWorkload))
        {
            var active = workloadList.First(IsSensitiveWorkload);
            decisions.Add(Decision(
                AegisMaintenanceDecisionKind.DelayForWorkload,
                "Delay non-critical maintenance",
                $"{active.Name} is active. Aegis should avoid scans that can steal disk, CPU, or network resources.",
                "After workload ends",
                active.MaintenanceGuidance,
                false,
                93));
        }

        if (workloadList.Any(item => item.Kind == AegisWorkloadKind.BatterySaving))
        {
            decisions.Add(Decision(
                AegisMaintenanceDecisionKind.PauseDiagnostics,
                "Preserve battery",
                "Battery mode is active, so diagnostics should stay passive unless the user starts them.",
                "When plugged in",
                "Use battery-aware polling and no automatic cleanup.",
                false,
                89));
        }

        if (Value(signals, "DiskFreePercent") < 10)
        {
            decisions.Add(Decision(
                AegisMaintenanceDecisionKind.RequireUserApproval,
                "Request storage cleanup approval",
                "Free space is below 10%. Aegis can prepare a safe cleanup preview but must not delete without approval.",
                "Immediate review",
                "Show categories, estimated recovery, and rollback notes before any action.",
                true,
                95));
        }

        if (workloadList.Any(item => item.Kind == AegisWorkloadKind.Idle) && IsOvernightCandidate(DateTimeOffset.Now))
        {
            decisions.Add(Decision(
                AegisMaintenanceDecisionKind.RunSafeScan,
                "Run safe maintenance",
                "The device appears idle during a low-interruption window.",
                "Now",
                "Safe scan only; no deletion or repair without user consent.",
                false,
                84));
        }
        else if (workloadList.Any(item => item.Kind == AegisWorkloadKind.Idle))
        {
            decisions.Add(Decision(
                AegisMaintenanceDecisionKind.QueueOvernight,
                "Queue overnight maintenance",
                "The device is idle, but an overnight window is safer for deeper checks.",
                "Tonight after 11 PM",
                "Prepare preview report and defer heavy work.",
                false,
                78));
        }

        if (insights.Any(item => item.Title.Contains("recurring", StringComparison.OrdinalIgnoreCase)))
        {
            decisions.Add(Decision(
                AegisMaintenanceDecisionKind.RemindOnly,
                "Surface recurring issue",
                "A behavior pattern is recurring. Aegis should explain the pattern before suggesting automation.",
                "Next command center refresh",
                "Recommendation-only until the user accepts a workflow.",
                false,
                76));
        }

        if (decisions.Count == 0)
        {
            decisions.Add(Decision(
                AegisMaintenanceDecisionKind.RemindOnly,
                "Stay passive",
                "No safe autonomous maintenance window is clear yet.",
                "Re-evaluate on next telemetry sample",
                "Monitor quietly and avoid surprise actions.",
                false,
                70));
        }

        await _store.WriteAsync(DecisionsFile, decisions, cancellationToken);
        return decisions;
    }

    private static bool IsSensitiveWorkload(AegisWorkloadSignal signal)
    {
        return signal.IsActive
            && (signal.Kind == AegisWorkloadKind.Gaming
                || signal.Kind == AegisWorkloadKind.Streaming
                || signal.Kind == AegisWorkloadKind.VideoEditing
                || signal.Kind == AegisWorkloadKind.VirtualMachine
                || signal.Kind == AegisWorkloadKind.Rendering
                || signal.Kind == AegisWorkloadKind.Development);
    }

    private static bool IsOvernightCandidate(DateTimeOffset now)
    {
        return now.Hour >= 23 || now.Hour < 6;
    }

    private static AegisAutonomousMaintenanceDecision Decision(
        AegisMaintenanceDecisionKind kind,
        string title,
        string reason,
        string window,
        string guard,
        bool confirmation,
        int confidence)
    {
        return new AegisAutonomousMaintenanceDecision(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, title, reason, window, guard, confirmation, confidence);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
