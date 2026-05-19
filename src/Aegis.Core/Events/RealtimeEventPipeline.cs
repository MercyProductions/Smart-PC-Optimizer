using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Events;

public sealed class RealtimeEventPipeline
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public RealtimeEventPipeline(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string TimelineFile => Path.Combine(_paths.Events, "realtime-event-timeline.json");

    public async Task<IReadOnlyList<AegisRealtimeEvent>> ObserveAsync(
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisRootCauseChain> chains,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var events = (await LoadTimelineAsync(200, cancellationToken)).ToList();
        var newEvents = BuildEvents(signals, chains).Where(candidate => !HasRecentDuplicate(events, candidate)).ToList();

        if (newEvents.Count > 0)
        {
            events.InsertRange(0, newEvents);
            await _store.WriteAsync(TimelineFile, events.Take(500).ToList(), cancellationToken);
        }

        return events.Take(200).ToList();
    }

    public async Task AddEventAsync(AegisRealtimeEvent realtimeEvent, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var events = (await LoadTimelineAsync(500, cancellationToken)).ToList();
        events.Insert(0, realtimeEvent);
        await _store.WriteAsync(TimelineFile, events.Take(500).ToList(), cancellationToken);
    }

    public async Task<IReadOnlyList<AegisRealtimeEvent>> LoadTimelineAsync(int count = 200, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var events = await _store.ReadAsync<List<AegisRealtimeEvent>>(TimelineFile, cancellationToken) ?? [];
        return events.OrderByDescending(item => item.OccurredAt).Take(count).ToList();
    }

    private static IEnumerable<AegisRealtimeEvent> BuildEvents(IReadOnlyDictionary<string, double> signals, IEnumerable<AegisRootCauseChain> chains)
    {
        var now = DateTimeOffset.Now;
        if (Value(signals, "CriticalServiceCrashes") >= 1)
        {
            yield return Event(now, AegisDiagnosticEventKind.ServiceCrash, "Service Control Manager", "Service failure detected", "Warning", $"Critical service crashes: {Value(signals, "CriticalServiceCrashes"):0}", "Open Service Health workflow and check owning service before restarting anything.");
        }

        if (Value(signals, "AppHangCount") >= 1 || chains.Any(chain => chain.Id.Contains("game-crash", StringComparison.OrdinalIgnoreCase)))
        {
            yield return Event(now, AegisDiagnosticEventKind.ApplicationHang, "Application Reliability", "Application hang or crash pattern detected", "Warning", $"App hangs: {Value(signals, "AppHangCount"):0}, game crashes: {Value(signals, "GameCrashCount"):0}", "Open Timeline Analysis and correlate with process, driver, and thermal events.");
        }

        if (Value(signals, "CpuTemperatureCelsius") >= 90 || Value(signals, "GpuTemperatureCelsius") >= 88)
        {
            yield return Event(now, AegisDiagnosticEventKind.ThermalSpike, "Thermal monitor", "Thermal spike detected", "Critical", $"CPU: {Value(signals, "CpuTemperatureCelsius"):0.#} C, GPU: {Value(signals, "GpuTemperatureCelsius"):0.#} C", "Pause optimization, inspect airflow, and use thermal audit before performance tuning.");
        }

        if (Value(signals, "DiskUsagePercent") >= 90)
        {
            yield return Event(now, AegisDiagnosticEventKind.DiskSaturation, "Disk monitor", "Disk saturation detected", "Warning", $"Disk active time: {Value(signals, "DiskUsagePercent"):0.#}%", "Check startup and background process graph before cleanup.");
        }

        if (Value(signals, "RamUsagePercent") >= 90 || Value(signals, "MemoryLeakSignals") >= 1)
        {
            yield return Event(now, AegisDiagnosticEventKind.MemoryLeak, "Memory monitor", "Memory pressure anomaly detected", "Warning", $"RAM: {Value(signals, "RamUsagePercent"):0.#}%, leak signals: {Value(signals, "MemoryLeakSignals"):0}", "Compare against baseline and inspect top memory process owners.");
        }

        if (Value(signals, "NetworkErrorCount") >= 2)
        {
            yield return Event(now, AegisDiagnosticEventKind.NetworkInstability, "Network monitor", "Network instability detected", "Warning", $"Network errors: {Value(signals, "NetworkErrorCount"):0}", "Open Network Tools handoff and run DNS or adapter diagnostics.");
        }

        if (Value(signals, "DriverWarningCount") >= 1 || Value(signals, "BsodCount") >= 1)
        {
            yield return Event(now, AegisDiagnosticEventKind.DriverFailure, "Driver Intelligence", "Driver failure risk detected", "Critical", $"Driver warnings: {Value(signals, "DriverWarningCount"):0}, BSOD indicators: {Value(signals, "BsodCount"):0}", "Review driver guidance and vendor diagnostics. No auto-download action is queued.");
        }
    }

    private static bool HasRecentDuplicate(IEnumerable<AegisRealtimeEvent> events, AegisRealtimeEvent candidate)
    {
        return events.Any(existing =>
            existing.Kind == candidate.Kind &&
            existing.Source.Equals(candidate.Source, StringComparison.OrdinalIgnoreCase) &&
            DateTimeOffset.Now - existing.OccurredAt < TimeSpan.FromMinutes(30));
    }

    private static AegisRealtimeEvent Event(DateTimeOffset now, AegisDiagnosticEventKind kind, string source, string summary, string severity, string evidence, string action)
    {
        return new AegisRealtimeEvent(Guid.NewGuid().ToString("N"), now, kind, source, summary, severity, evidence, action, false);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
