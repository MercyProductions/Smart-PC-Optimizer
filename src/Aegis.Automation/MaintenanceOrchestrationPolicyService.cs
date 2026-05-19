using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Automation;

public sealed class MaintenanceOrchestrationPolicyService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public MaintenanceOrchestrationPolicyService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string PolicyFile => Path.Combine(_paths.Automation, "maintenance-orchestration-policy.json");

    public async Task<IReadOnlyList<AegisResourceOrchestrationDecision>> PlanAsync(
        IEnumerable<AegisPerformancePolicy> performancePolicies,
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisEnvironmentSignal> environment,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var decisions = new List<AegisResourceOrchestrationDecision>();
        if (environment.Any(signal => signal.Kind == AegisEnvironmentSignalKind.PowerSource && signal.Status.Contains("Battery", StringComparison.OrdinalIgnoreCase)))
        {
            decisions.Add(Decision(AegisResourceDecisionKind.DelayMaintenance, "Battery mode is active.", "automation", "Wait until plugged in unless user explicitly starts a safe scan.", 88, true));
        }

        if (Value(signals, "RamUsagePercent") > 85)
        {
            decisions.Add(Decision(AegisResourceDecisionKind.ThrottleBackgroundWork, "RAM pressure exceeds maintenance budget.", "monitoring", "Increase polling interval and avoid deep scans.", 82, false));
        }

        if (Value(signals, "DiskFreePercent") < 15)
        {
            decisions.Add(Decision(AegisResourceDecisionKind.RecommendUserAction, "Storage pressure is high enough to justify user-reviewed cleanup planning.", "storage", "Show cleanup report; do not delete automatically.", 86, true));
        }

        if (decisions.Count == 0)
        {
            decisions.Add(Decision(AegisResourceDecisionKind.RunNow, $"Performance policies loaded: {performancePolicies.Count()}.", "automation", "Safe scans can run at normal low priority.", 72, false));
        }

        await _store.WriteAsync(PolicyFile, decisions, cancellationToken);
        return decisions;
    }

    private static AegisResourceOrchestrationDecision Decision(AegisResourceDecisionKind kind, string reason, string module, string timing, int confidence, bool approval)
    {
        return new AegisResourceOrchestrationDecision(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, reason, module, timing, confidence, approval);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
