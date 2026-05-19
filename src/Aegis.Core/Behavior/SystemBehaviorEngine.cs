using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Behavior;

public sealed class SystemBehaviorEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public SystemBehaviorEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string SignalsFile => Path.Combine(_paths.Intelligence, "behavior-signals.json");
    private string InsightsFile => Path.Combine(_paths.Intelligence, "behavior-insights.json");

    public async Task<(IReadOnlyList<AegisBehaviorSignal> Signals, IReadOnlyList<AegisBehaviorInsight> Insights)> AnalyzeAsync(
        IReadOnlyDictionary<string, double> metrics,
        IEnumerable<AegisWorkloadSignal> workloads,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var signals = new List<AegisBehaviorSignal>
        {
            Signal(AegisBehaviorSignalKind.BootHabit, "Boot sequence", Value(metrics, "BootTimeSeconds"), "seconds", "Estimated boot duration from launcher telemetry."),
            Signal(AegisBehaviorSignalKind.ResourceSpike, "RAM pressure", Value(metrics, "RamUsagePercent"), "%", "Current memory pressure estimate."),
            Signal(AegisBehaviorSignalKind.BackgroundActivity, "Background process load", Value(metrics, "BackgroundProcessCount"), "processes", "Foreground-safe process count snapshot.")
        };

        if (workloads.Any(item => item.Kind == AegisWorkloadKind.Idle))
        {
            signals.Add(Signal(AegisBehaviorSignalKind.IdlePeriod, "Idle opportunity", 1, "window", "Workload classifier found a safe idle window."));
        }

        if (Value(metrics, "AppCrashCount") + Value(metrics, "AppHangCount") > 0)
        {
            signals.Add(Signal(AegisBehaviorSignalKind.CrashCorrelation, "App instability", Value(metrics, "AppCrashCount") + Value(metrics, "AppHangCount"), "events", "Crash or hang telemetry is present."));
        }

        var insights = BuildInsights(signals, workloads).ToList();
        await _store.WriteAsync(SignalsFile, signals, cancellationToken);
        await _store.WriteAsync(InsightsFile, insights, cancellationToken);
        return (signals, insights);
    }

    private static IEnumerable<AegisBehaviorInsight> BuildInsights(
        IReadOnlyList<AegisBehaviorSignal> signals,
        IEnumerable<AegisWorkloadSignal> workloads)
    {
        var ram = signals.FirstOrDefault(item => item.Kind == AegisBehaviorSignalKind.ResourceSpike);
        if (ram is not null && ram.Value >= 85)
        {
            yield return new AegisBehaviorInsight(
                "behavior.ram-pressure",
                "Recurring memory pressure risk",
                "Memory pressure is high enough that Aegis should avoid heavy scans and prioritize lightweight recommendations.",
                "If this repeats, startup and browser recommendations should rise in priority.",
                "Build a personalized plan around startup review, browser session guidance, and scan throttling.",
                84,
                [ram.Id]);
        }

        var boot = signals.FirstOrDefault(item => item.Kind == AegisBehaviorSignalKind.BootHabit);
        if (boot is not null && boot.Value >= 45)
        {
            yield return new AegisBehaviorInsight(
                "behavior.boot-slowdown",
                "Recurring boot slowdown risk",
                "Boot time is trending beyond the healthy target.",
                "Startup audits become more valuable if this persists across snapshots.",
                "Track startup entries, scheduled tasks, and service changes before recommending disables.",
                80,
                [boot.Id]);
        }

        if (workloads.Any(item => item.Kind == AegisWorkloadKind.Gaming))
        {
            yield return new AegisBehaviorInsight(
                "behavior.gaming-guard",
                "Gaming hours should be protected",
                "A gaming workload is active, so maintenance should become suggestion-only.",
                "Running cleanup or diagnostics now may affect latency.",
                "Defer maintenance, reduce monitoring overhead, and restore normal behavior after the session.",
                91,
                workloads.Where(item => item.Kind == AegisWorkloadKind.Gaming).Select(item => item.Id).ToList());
        }
    }

    private static AegisBehaviorSignal Signal(AegisBehaviorSignalKind kind, string subject, double value, string unit, string evidence)
    {
        return new AegisBehaviorSignal(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, subject, value, unit, evidence);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
