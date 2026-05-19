using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Monitoring;

public sealed class PerformancePolicyService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PerformancePolicyService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string PoliciesFile => Path.Combine(_paths.Analysis, "performance-policies.json");

    public async Task<IReadOnlyList<AegisPerformancePolicy>> LoadPoliciesAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var policies = new List<AegisPerformancePolicy>
        {
            Policy(AegisPerformancePolicyKind.IdleCpuBudget, "Aegis background runtime", 1.5, "%", "Defer noncritical scans when average CPU budget is exceeded.", "Exponential backoff up to 30 minutes."),
            Policy(AegisPerformancePolicyKind.MemoryBudget, "Launcher and service combined", 180, "MB", "Prefer streaming summaries and bounded histories.", "Trim in-memory collections after refresh."),
            Policy(AegisPerformancePolicyKind.TelemetryBatching, "Telemetry writer", 60, "seconds", "Batch passive samples and write in small bursts.", "Delay writes during high disk pressure."),
            Policy(AegisPerformancePolicyKind.BackgroundThrottling, "Automation and diagnostics", 70, "system load score", "Throttle background work when device pressure is elevated.", "Run reminders instead of workflows."),
            Policy(AegisPerformancePolicyKind.SmartPollingInterval, "Live monitoring", 5, "seconds", "Use adaptive polling intervals based on foreground activity.", "Move to 30-60 seconds when idle or on battery.")
        };

        await _store.WriteAsync(PoliciesFile, policies, cancellationToken);
        return policies;
    }

    public TimeSpan RecommendPollingInterval(IReadOnlyDictionary<string, double> signals)
    {
        var onBattery = signals.TryGetValue("OnBattery", out var battery) && battery > 0;
        var highLoad = signals.TryGetValue("RamUsagePercent", out var ram) && ram > 85;
        var thermal = Math.Max(Value(signals, "CpuTemperatureCelsius"), Value(signals, "GpuTemperatureCelsius"));
        if (onBattery || thermal > 80) return TimeSpan.FromSeconds(60);
        if (highLoad) return TimeSpan.FromSeconds(30);
        return TimeSpan.FromSeconds(10);
    }

    private static AegisPerformancePolicy Policy(AegisPerformancePolicyKind kind, string target, double budget, string unit, string enforcement, string backoff)
    {
        return new AegisPerformancePolicy($"performance.{kind.ToString().ToLowerInvariant()}", kind, target, budget, unit, enforcement, backoff);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
