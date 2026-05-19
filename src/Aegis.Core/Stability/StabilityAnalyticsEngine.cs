using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Stability;

public sealed class StabilityAnalyticsEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public StabilityAnalyticsEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string StabilityFile => Path.Combine(_paths.Stability, "stability-analytics.json");

    public async Task<AegisStabilityAnalytics> BuildAsync(
        IEnumerable<AegisRealtimeEvent> realtimeEvents,
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisReliabilityPattern> patterns,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var events = realtimeEvents.Select(ConvertEvent).ToList();
        AddSyntheticEvents(events, signals);

        var heatmap = events
            .GroupBy(item => new { Area = AreaFor(item), Bucket = item.OccurredAt.ToString("ddd HH:00") })
            .Select(group => new AegisReliabilityHeatmapCell(
                group.Key.Area,
                group.Key.Bucket,
                group.Count(),
                Math.Clamp((int)Math.Round(group.Average(item => item.SeverityScore)), 0, 100),
                group.OrderByDescending(item => item.SeverityScore).First().Kind.ToString()))
            .OrderByDescending(item => item.SeverityScore)
            .Take(60)
            .ToList();

        var clusters = BuildClusters(events, patterns);
        var analytics = new AegisStabilityAnalytics(
            DateTimeOffset.Now,
            events.OrderByDescending(item => item.OccurredAt).Take(200).ToList(),
            heatmap,
            clusters,
            BuildTimeline(events));

        await _store.WriteAsync(StabilityFile, analytics, cancellationToken);
        return analytics;
    }

    private static AegisStabilityEvent ConvertEvent(AegisRealtimeEvent item)
    {
        var kind = item.Kind switch
        {
            AegisDiagnosticEventKind.ApplicationHang => AegisStabilityEventKind.Hang,
            AegisDiagnosticEventKind.DriverFailure => AegisStabilityEventKind.DriverReset,
            AegisDiagnosticEventKind.ServiceCrash => AegisStabilityEventKind.ServiceInstability,
            _ => AegisStabilityEventKind.EventViewerCritical
        };

        return new AegisStabilityEvent(item.Id, item.OccurredAt, kind, item.Source, item.Summary, item.Evidence, item.Severity.Equals("Critical", StringComparison.OrdinalIgnoreCase) ? 90 : 65);
    }

    private static void AddSyntheticEvents(List<AegisStabilityEvent> events, IReadOnlyDictionary<string, double> signals)
    {
        AddIf(events, Value(signals, "AppCrashCount"), AegisStabilityEventKind.AppCrash, "Applications", "Application crash signals present.");
        AddIf(events, Value(signals, "AppHangCount"), AegisStabilityEventKind.Hang, "Applications", "Application hang signals present.");
        AddIf(events, Value(signals, "DriverWarningCount") + Value(signals, "BsodCount"), AegisStabilityEventKind.DriverReset, "Drivers", "Driver or BSOD indicators present.");
        AddIf(events, Value(signals, "CriticalServiceCrashes"), AegisStabilityEventKind.ServiceInstability, "Services", "Critical service crash signals present.");
        AddIf(events, Value(signals, "UnexpectedShutdownCount"), AegisStabilityEventKind.UnexpectedShutdown, "System", "Unexpected shutdown signal present.");
    }

    private static void AddIf(List<AegisStabilityEvent> events, double count, AegisStabilityEventKind kind, string source, string summary)
    {
        for (var i = 0; i < Math.Min((int)count, 6); i++)
        {
            events.Add(new AegisStabilityEvent(Guid.NewGuid().ToString("N"), DateTimeOffset.Now.AddMinutes(-i * 23), kind, source, summary, $"{count:0} local signal(s).", Math.Clamp(55 + (int)count * 8, 55, 95)));
        }
    }

    private static IReadOnlyList<AegisFailureCluster> BuildClusters(IEnumerable<AegisStabilityEvent> events, IEnumerable<AegisReliabilityPattern> patterns)
    {
        var clusters = events
            .GroupBy(item => item.Kind)
            .Where(group => group.Count() >= 2)
            .Select(group => new AegisFailureCluster(
                $"cluster.{group.Key.ToString().ToLowerInvariant()}",
                $"{group.Key} cluster",
                group.Select(item => item.Source).Distinct().Take(6).ToList(),
                $"{group.Count()} related stability events were observed.",
                CauseFor(group.Key),
                Math.Clamp(55 + group.Count() * 8, 55, 95)))
            .ToList();

        clusters.AddRange(patterns
            .Where(pattern => pattern.RiskScore >= 70)
            .Select(pattern => new AegisFailureCluster(
                $"cluster.pattern.{pattern.Id}",
                pattern.Title,
                pattern.LeadingIndicators.Take(6).ToList(),
                pattern.Evidence,
                pattern.PreventionAction,
                pattern.RiskScore)));

        return clusters.OrderByDescending(item => item.ConfidenceScore).Take(40).ToList();
    }

    private static IReadOnlyList<string> BuildTimeline(IEnumerable<AegisStabilityEvent> events)
    {
        var timeline = events
            .OrderByDescending(item => item.OccurredAt)
            .Take(12)
            .Select(item => $"{item.OccurredAt:g} - {item.Kind}: {item.Summary}")
            .ToList();

        return timeline.Count == 0 ? ["No recent stability failures in local history."] : timeline;
    }

    private static string AreaFor(AegisStabilityEvent item)
    {
        return item.Kind switch
        {
            AegisStabilityEventKind.DriverReset => "Drivers",
            AegisStabilityEventKind.ServiceInstability => "Services",
            AegisStabilityEventKind.UnexpectedShutdown => "Power",
            _ => "Applications"
        };
    }

    private static string CauseFor(AegisStabilityEventKind kind)
    {
        return kind switch
        {
            AegisStabilityEventKind.DriverReset => "Driver stack instability or GPU reset pattern.",
            AegisStabilityEventKind.ServiceInstability => "Repeated service crash or dependency issue.",
            AegisStabilityEventKind.UnexpectedShutdown => "Power, thermal, or crash path should be isolated.",
            AegisStabilityEventKind.Hang => "Foreground app contention, runtime issue, or storage stall.",
            _ => "Application reliability should be correlated with process and event history."
        };
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
