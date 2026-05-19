using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Reliability;

public sealed class ReliabilityEngineeringEngine
{
    public IReadOnlyList<AegisReliabilityPattern> Analyze(
        AegisSystemStateSnapshot snapshot,
        IEnumerable<AegisRootCauseChain> chains,
        IEnumerable<AegisRealtimeEvent> events,
        IEnumerable<AegisAnomaly> anomalies)
    {
        var patterns = new List<AegisReliabilityPattern>();
        var chainList = chains.ToList();
        var eventList = events.ToList();
        var anomalyList = anomalies.ToList();

        AddCrashPrecursorPattern(patterns, snapshot, chainList, eventList);
        AddGradualDegradationPattern(patterns, snapshot, anomalyList);
        AddStartupTrendPattern(patterns, snapshot, chainList, anomalyList);
        AddMemoryLeakPattern(patterns, snapshot, eventList, anomalyList);
        AddThermalDeteriorationPattern(patterns, snapshot, eventList, anomalyList);
        AddDiskResponsePattern(patterns, snapshot, chainList, anomalyList);

        return patterns
            .OrderByDescending(pattern => pattern.RiskScore)
            .ThenBy(pattern => pattern.Title)
            .ToList();
    }

    private static void AddCrashPrecursorPattern(List<AegisReliabilityPattern> patterns, AegisSystemStateSnapshot snapshot, IReadOnlyList<AegisRootCauseChain> chains, IReadOnlyList<AegisRealtimeEvent> events)
    {
        var stability = Score(snapshot, AegisReliabilityScoreKind.Stability);
        var hasCrashChain = chains.Any(chain => chain.Id.Contains("driver", StringComparison.OrdinalIgnoreCase) || chain.Id.Contains("gpu", StringComparison.OrdinalIgnoreCase));
        var hasCrashEvent = events.Any(item => item.Kind is AegisDiagnosticEventKind.DriverFailure or AegisDiagnosticEventKind.ApplicationHang);
        if (stability >= 85 && !hasCrashChain && !hasCrashEvent)
        {
            return;
        }

        patterns.Add(new AegisReliabilityPattern(
            "pattern.crash-precursors",
            "Crash precursor pattern",
            "Stability",
            $"Stability score {stability}; crash chain: {hasCrashChain}; crash event: {hasCrashEvent}",
            ["Driver warnings", "Application hangs", "Service crashes", "BSOD indicators"],
            "Generate a reliability diagnostic bundle and run the driver/runtime mapping before repair.",
            Math.Clamp(100 - stability + (hasCrashEvent ? 12 : 0), 15, 95),
            hasCrashChain && hasCrashEvent ? "High" : "Medium"));
    }

    private static void AddGradualDegradationPattern(List<AegisReliabilityPattern> patterns, AegisSystemStateSnapshot snapshot, IReadOnlyList<AegisAnomaly> anomalies)
    {
        var degradedAreas = snapshot.Areas.Count(area => area.Score < 80);
        if (degradedAreas < 2 && anomalies.Count < 2)
        {
            return;
        }

        patterns.Add(new AegisReliabilityPattern(
            "pattern.gradual-degradation",
            "Gradual degradation across subsystems",
            "Prevention",
            $"{degradedAreas} areas below 80 and {anomalies.Count} baseline anomalies.",
            ["Multiple subsystem scores declining", "Baseline anomalies", "Recurring warnings"],
            "Prioritize the lowest score first and avoid broad cleanup until ownership is mapped.",
            Math.Clamp(degradedAreas * 14 + anomalies.Count * 6, 20, 90),
            degradedAreas >= 3 ? "High" : "Medium"));
    }

    private static void AddStartupTrendPattern(List<AegisReliabilityPattern> patterns, AegisSystemStateSnapshot snapshot, IReadOnlyList<AegisRootCauseChain> chains, IReadOnlyList<AegisAnomaly> anomalies)
    {
        var startup = Score(snapshot, AegisReliabilityScoreKind.StartupEfficiency);
        var chain = chains.FirstOrDefault(item => item.Id.Contains("startup", StringComparison.OrdinalIgnoreCase));
        var anomaly = anomalies.FirstOrDefault(item => item.Metric.Contains("Boot", StringComparison.OrdinalIgnoreCase));
        if (startup >= 85 && chain is null && anomaly is null)
        {
            return;
        }

        patterns.Add(new AegisReliabilityPattern(
            "pattern.slow-startup-trend",
            "Slow startup trend",
            "Startup",
            chain?.Evidence ?? anomaly?.Explanation ?? $"Startup score {startup}",
            ["Boot time above baseline", "Startup slowdown estimate", "Disk pressure at sign-in"],
            "Run startup dependency tree and delayed-launch simulation before disabling anything.",
            Math.Clamp(100 - startup + (chain is not null ? 10 : 0), 12, 85),
            chain is not null ? "High" : "Medium"));
    }

    private static void AddMemoryLeakPattern(List<AegisReliabilityPattern> patterns, AegisSystemStateSnapshot snapshot, IReadOnlyList<AegisRealtimeEvent> events, IReadOnlyList<AegisAnomaly> anomalies)
    {
        var memoryEvent = events.Any(item => item.Kind == AegisDiagnosticEventKind.MemoryLeak);
        var memoryAnomaly = anomalies.Any(item => item.Metric.Contains("Ram", StringComparison.OrdinalIgnoreCase));
        if (!memoryEvent && !memoryAnomaly)
        {
            return;
        }

        patterns.Add(new AegisReliabilityPattern(
            "pattern.memory-leak-behavior",
            "Memory leak behavior",
            "Resource Pressure",
            $"Memory event: {memoryEvent}; memory anomaly: {memoryAnomaly}",
            ["RAM above baseline", "Repeated high memory pressure", "Process count growth"],
            "Track process ownership over time and recommend restart or app-specific fix only for the owner.",
            memoryEvent && memoryAnomaly ? 78 : 55,
            memoryEvent && memoryAnomaly ? "High" : "Medium"));
    }

    private static void AddThermalDeteriorationPattern(List<AegisReliabilityPattern> patterns, AegisSystemStateSnapshot snapshot, IReadOnlyList<AegisRealtimeEvent> events, IReadOnlyList<AegisAnomaly> anomalies)
    {
        var thermal = Score(snapshot, AegisReliabilityScoreKind.Thermal);
        var thermalEvent = events.Any(item => item.Kind == AegisDiagnosticEventKind.ThermalSpike);
        var thermalAnomaly = anomalies.Any(item => item.Metric.Contains("Temperature", StringComparison.OrdinalIgnoreCase));
        if (thermal >= 88 && !thermalEvent && !thermalAnomaly)
        {
            return;
        }

        patterns.Add(new AegisReliabilityPattern(
            "pattern.thermal-deterioration",
            "Thermal deterioration risk",
            "Thermal",
            $"Thermal score {thermal}; event: {thermalEvent}; anomaly: {thermalAnomaly}",
            ["Temperature above baseline", "Thermal spikes", "Power throttle signals"],
            "Pause performance optimization and run thermal audit before changing power plans.",
            Math.Clamp(100 - thermal + (thermalEvent ? 18 : 0), 18, 95),
            thermalEvent ? "High" : "Medium"));
    }

    private static void AddDiskResponsePattern(List<AegisReliabilityPattern> patterns, AegisSystemStateSnapshot snapshot, IReadOnlyList<AegisRootCauseChain> chains, IReadOnlyList<AegisAnomaly> anomalies)
    {
        var storage = Score(snapshot, AegisReliabilityScoreKind.StorageHealth);
        var diskChain = chains.Any(item => item.Id.Contains("disk", StringComparison.OrdinalIgnoreCase));
        var diskAnomaly = anomalies.Any(item => item.Metric.Contains("Disk", StringComparison.OrdinalIgnoreCase));
        if (storage >= 85 && !diskChain && !diskAnomaly)
        {
            return;
        }

        patterns.Add(new AegisReliabilityPattern(
            "pattern.disk-response-slowdown",
            "Disk response slowdown",
            "Storage",
            $"Storage score {storage}; disk chain: {diskChain}; disk anomaly: {diskAnomaly}",
            ["High disk active time", "Low free space", "Startup disk pressure", "Storage warnings"],
            "Run storage intelligence and startup correlation before cleanup recommendations.",
            Math.Clamp(100 - storage + (diskChain ? 12 : 0), 15, 90),
            diskChain && diskAnomaly ? "High" : "Medium"));
    }

    private static int Score(AegisSystemStateSnapshot snapshot, AegisReliabilityScoreKind kind)
    {
        return snapshot.Scores.FirstOrDefault(score => score.Kind == kind)?.Score ?? 100;
    }
}
