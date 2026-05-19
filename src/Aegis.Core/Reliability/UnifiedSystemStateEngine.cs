using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Reliability;

public sealed class UnifiedSystemStateEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public UnifiedSystemStateEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string SnapshotsFile => Path.Combine(_paths.Reliability, "system-state-snapshots.json");

    public async Task<AegisSystemStateSnapshot> BuildAsync(
        IEnumerable<AegisTelemetryRecord> telemetry,
        IEnumerable<AegisRootCauseChain> chains,
        IEnumerable<AegisRealtimeEvent> events,
        IEnumerable<AegisAnomaly> anomalies,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var latest = telemetry
            .GroupBy(record => record.Metric, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(record => record.CreatedAt).First().Value, StringComparer.OrdinalIgnoreCase);

        var chainList = chains.ToList();
        var eventList = events.ToList();
        var anomalyList = anomalies.ToList();
        var scores = BuildScores(latest, chainList, eventList, anomalyList);
        var overall = WeightedOverall(scores);
        var areas = BuildAreas(scores, latest, chainList, eventList, anomalyList);
        var snapshot = new AegisSystemStateSnapshot(
            Guid.NewGuid().ToString("N"),
            DateTimeOffset.Now,
            overall,
            scores,
            areas,
            BuildRisks(scores, chainList, eventList, anomalyList),
            BuildPreventionPriorities(scores, chainList, anomalyList));

        await SaveSnapshotAsync(snapshot, cancellationToken);
        return snapshot;
    }

    public async Task<IReadOnlyList<AegisSystemStateSnapshot>> LoadHistoryAsync(int count = 120, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var snapshots = await _store.ReadAsync<List<AegisSystemStateSnapshot>>(SnapshotsFile, cancellationToken) ?? [];
        return snapshots.OrderByDescending(item => item.CreatedAt).Take(count).ToList();
    }

    private async Task SaveSnapshotAsync(AegisSystemStateSnapshot snapshot, CancellationToken cancellationToken)
    {
        var snapshots = (await LoadHistoryAsync(240, cancellationToken)).ToList();
        snapshots.Insert(0, snapshot);
        await _store.WriteAsync(SnapshotsFile, snapshots.Take(240).ToList(), cancellationToken);
    }

    private static IReadOnlyList<AegisReliabilityScore> BuildScores(
        IReadOnlyDictionary<string, double> latest,
        IReadOnlyList<AegisRootCauseChain> chains,
        IReadOnlyList<AegisRealtimeEvent> events,
        IReadOnlyList<AegisAnomaly> anomalies)
    {
        var stability = ClampScore(100
            - Value(latest, "CriticalServiceCrashes") * 12
            - Value(latest, "BsodCount") * 25
            - Value(latest, "AppHangCount") * 8
            - Value(latest, "DriverWarningCount") * 10
            - events.Count(item => item.Kind is AegisDiagnosticEventKind.DriverFailure or AegisDiagnosticEventKind.ApplicationHang) * 6);

        var gaming = ClampScore(100
            - Value(latest, "OverlayConflictCount") * 7
            - Math.Max(0, Value(latest, "GpuTemperatureCelsius") - 82) * 2
            - Value(latest, "GameCrashCount") * 12
            - Math.Max(0, Value(latest, "BackgroundProcessCount") - 70) * 0.5);

        var storage = ClampScore(100
            - Value(latest, "DiskHealthWarnings") * 35
            - Math.Max(0, Value(latest, "DiskUsagePercent") - 80) * 1.5
            - Math.Max(0, 15 - Value(latest, "DiskFreePercent")) * 1.2);

        var security = ClampScore(100
            - Value(latest, "DefenderDisabled") * 35
            - Value(latest, "FirewallDisabled") * 35
            - Value(latest, "FailedUpdateCount") * 8
            - Value(latest, "SecurityCenterWarnings") * 10);

        var thermal = ClampScore(100
            - Math.Max(0, Value(latest, "CpuTemperatureCelsius") - 78) * 2
            - Math.Max(0, Value(latest, "GpuTemperatureCelsius") - 82) * 2
            - Value(latest, "PowerThrottleSignals") * 12);

        var startup = ClampScore(100
            - Value(latest, "StartupSlowdownSeconds") * 1.6
            - Math.Max(0, Value(latest, "StartupAppCount") - 10) * 2
            - Math.Max(0, Value(latest, "BootTimeSeconds") - 35) * 0.8);

        var network = ClampScore(100
            - Value(latest, "NetworkErrorCount") * 12
            - Value(latest, "NetworkDropCount") * 10
            - Value(latest, "DnsFailureCount") * 8);

        return
        [
            Score(AegisReliabilityScoreKind.Stability, stability, 1.25, Evidence(latest, "CriticalServiceCrashes", "BsodCount", "AppHangCount"), TrendFor(anomalies, "Stability"), "Prevent crash loops before repairs are needed."),
            Score(AegisReliabilityScoreKind.Gaming, gaming, 1.05, Evidence(latest, "OverlayConflictCount", "GameCrashCount", "BackgroundProcessCount"), TrendFor(anomalies, "Gaming"), "Keep gaming sessions stable without broad app killing."),
            Score(AegisReliabilityScoreKind.StorageHealth, storage, 1.2, Evidence(latest, "DiskUsagePercent", "DiskHealthWarnings", "DiskFreePercent"), TrendFor(anomalies, "Disk"), "Prevent disk pressure and storage degradation."),
            Score(AegisReliabilityScoreKind.Security, security, 1.2, Evidence(latest, "DefenderDisabled", "FirewallDisabled", "FailedUpdateCount"), TrendFor(anomalies, "Security"), "Keep security services and update dependencies healthy."),
            Score(AegisReliabilityScoreKind.Thermal, thermal, 1.0, Evidence(latest, "CpuTemperatureCelsius", "GpuTemperatureCelsius", "PowerThrottleSignals"), TrendFor(anomalies, "Temperature"), "Prevent throttling and heat-linked instability."),
            Score(AegisReliabilityScoreKind.StartupEfficiency, startup, 0.9, Evidence(latest, "StartupAppCount", "StartupSlowdownSeconds", "BootTimeSeconds"), TrendFor(anomalies, "Boot"), "Reduce sign-in drag through reversible startup changes."),
            Score(AegisReliabilityScoreKind.NetworkReliability, network, 0.85, Evidence(latest, "NetworkErrorCount", "NetworkDropCount", "DnsFailureCount"), TrendFor(anomalies, "Network"), "Keep connectivity reliable for updates, games, and support.")
        ];
    }

    private static IReadOnlyList<AegisSystemStateAreaStatus> BuildAreas(
        IReadOnlyList<AegisReliabilityScore> scores,
        IReadOnlyDictionary<string, double> latest,
        IReadOnlyList<AegisRootCauseChain> chains,
        IReadOnlyList<AegisRealtimeEvent> events,
        IReadOnlyList<AegisAnomaly> anomalies)
    {
        return new List<AegisSystemStateAreaStatus>
        {
            Area(AegisSystemStateArea.SystemHealth, WeightedOverall(scores), $"{chains.Count} chains, {events.Count} events", "Use Maintenance Center for the highest priority item."),
            Area(AegisSystemStateArea.Stability, scores.First(item => item.Kind == AegisReliabilityScoreKind.Stability).Score, Evidence(latest, "CriticalServiceCrashes", "BsodCount", "AppHangCount"), "Run reliability repair flow for repeated instability."),
            Area(AegisSystemStateArea.Thermal, scores.First(item => item.Kind == AegisReliabilityScoreKind.Thermal).Score, Evidence(latest, "CpuTemperatureCelsius", "GpuTemperatureCelsius"), "Use thermal audit before performance tuning."),
            Area(AegisSystemStateArea.ResourcePressure, ClampScore(100 - Value(latest, "RamUsagePercent") * 0.35 - Value(latest, "CpuUsagePercent") * 0.2), Evidence(latest, "CpuUsagePercent", "RamUsagePercent", "BackgroundProcessCount"), "Map resource pressure to process ownership."),
            Area(AegisSystemStateArea.DriverState, ClampScore(100 - Value(latest, "DriverWarningCount") * 18), Evidence(latest, "DriverWarningCount", "BsodCount"), "Use driver/runtime mapping before vendor changes."),
            Area(AegisSystemStateArea.SecurityPosture, scores.First(item => item.Kind == AegisReliabilityScoreKind.Security).Score, Evidence(latest, "DefenderDisabled", "FirewallDisabled", "FailedUpdateCount"), "Keep security services and update dependencies validated."),
            Area(AegisSystemStateArea.StorageCondition, scores.First(item => item.Kind == AegisReliabilityScoreKind.StorageHealth).Score, Evidence(latest, "DiskUsagePercent", "DiskHealthWarnings"), "Review storage intelligence findings without auto-delete."),
            Area(AegisSystemStateArea.NetworkReliability, scores.First(item => item.Kind == AegisReliabilityScoreKind.NetworkReliability).Score, Evidence(latest, "NetworkErrorCount", "DnsFailureCount"), "Generate network diagnostics if failures repeat.")
        }.Select(area => area with { Trend = TrendFor(anomalies, area.Area.ToString()) }).ToList();
    }

    private static IReadOnlyList<string> BuildRisks(
        IReadOnlyList<AegisReliabilityScore> scores,
        IReadOnlyList<AegisRootCauseChain> chains,
        IReadOnlyList<AegisRealtimeEvent> events,
        IReadOnlyList<AegisAnomaly> anomalies)
    {
        var risks = new List<string>();
        risks.AddRange(scores.Where(score => score.Score < 75).Select(score => $"{score.Kind}: score {score.Score}"));
        risks.AddRange(chains.Where(chain => chain.ImpactScore >= 20).Select(chain => chain.Title));
        risks.AddRange(events.Where(item => item.Severity == "Critical").Select(item => item.Summary));
        risks.AddRange(anomalies.Where(item => item.Severity == "Critical").Select(item => item.Explanation));
        return risks.Distinct().Take(8).ToList();
    }

    private static IReadOnlyList<string> BuildPreventionPriorities(
        IReadOnlyList<AegisReliabilityScore> scores,
        IReadOnlyList<AegisRootCauseChain> chains,
        IReadOnlyList<AegisAnomaly> anomalies)
    {
        return scores
            .Where(score => score.Score < 85)
            .OrderBy(score => score.Score)
            .Select(score => score.PreventionFocus)
            .Concat(chains.OrderByDescending(chain => chain.ImpactScore).Select(chain => chain.SuggestedAction))
            .Concat(anomalies.Select(anomaly => anomaly.SuggestedAction))
            .Distinct()
            .Take(8)
            .ToList();
    }

    private static AegisReliabilityScore Score(AegisReliabilityScoreKind kind, int score, double weight, string evidence, string trend, string focus)
    {
        return new AegisReliabilityScore(kind, score, weight, evidence, trend, focus);
    }

    private static AegisSystemStateAreaStatus Area(AegisSystemStateArea area, int score, string evidence, string action)
    {
        var status = score >= 90 ? "Healthy" : score >= 75 ? "Watch" : score >= 60 ? "Degrading" : "At Risk";
        return new AegisSystemStateAreaStatus(area, score, status, evidence, "Stable", action);
    }

    private static int WeightedOverall(IEnumerable<AegisReliabilityScore> scores)
    {
        var list = scores.ToList();
        var totalWeight = list.Sum(score => score.Weight);
        if (totalWeight <= 0)
        {
            return 100;
        }

        return ClampScore(list.Sum(score => score.Score * score.Weight) / totalWeight);
    }

    private static string Evidence(IReadOnlyDictionary<string, double> latest, params string[] metrics)
    {
        return string.Join(", ", metrics.Select(metric => $"{metric}: {Value(latest, metric):0.##}"));
    }

    private static string TrendFor(IEnumerable<AegisAnomaly> anomalies, string token)
    {
        return anomalies.Any(item => item.Metric.Contains(token, StringComparison.OrdinalIgnoreCase) || item.Explanation.Contains(token, StringComparison.OrdinalIgnoreCase))
            ? "Anomalous"
            : "Stable";
    }

    private static double Value(IReadOnlyDictionary<string, double> latest, string metric)
    {
        return latest.TryGetValue(metric, out var value) ? value : 0;
    }

    private static int ClampScore(double score)
    {
        return Math.Clamp((int)Math.Round(score), 0, 100);
    }
}
