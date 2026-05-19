using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Intelligence;

public sealed class CrossModuleIntelligenceEngine
{
    public IReadOnlyList<AegisCrossModuleInsight> Analyze(
        IEnumerable<AegisRootCauseChain> chains,
        IEnumerable<AegisReliabilityPattern> patterns,
        IEnumerable<AegisRealtimeEvent> events,
        IEnumerable<AegisAssistedRecommendation> recommendations,
        IEnumerable<AegisAnomaly> anomalies)
    {
        var chainList = chains.ToList();
        var patternList = patterns.ToList();
        var eventList = events.ToList();
        var recommendationList = recommendations.ToList();
        var anomalyList = anomalies.ToList();
        var insights = new List<AegisCrossModuleInsight>();

        AddCrashMemoryStartupInsight(insights, chainList, patternList, eventList, anomalyList);
        AddGamingThermalInsight(insights, chainList, patternList, eventList);
        AddUpdateSecurityInsight(insights, chainList, recommendationList);
        AddStorageStartupInsight(insights, chainList, anomalyList);

        if (insights.Count == 0)
        {
            insights.Add(new AegisCrossModuleInsight(
                "insight.system-stable",
                "No cross-module root cause cluster",
                "Current module signals do not form a strong shared root-cause cluster.",
                ["runtime", "monitoring", "optimizer", "diagnostics"],
                ["No high-confidence combined pattern."],
                "No shared root cause detected.",
                "Continue monitoring and preserve current baselines.",
                72));
        }

        return insights.OrderByDescending(item => item.ConfidenceScore).ToList();
    }

    private static void AddCrashMemoryStartupInsight(
        List<AegisCrossModuleInsight> insights,
        IReadOnlyList<AegisRootCauseChain> chains,
        IReadOnlyList<AegisReliabilityPattern> patterns,
        IReadOnlyList<AegisRealtimeEvent> events,
        IReadOnlyList<AegisAnomaly> anomalies)
    {
        var crash = patterns.Any(item => item.Id.Contains("crash", StringComparison.OrdinalIgnoreCase)) || events.Any(item => item.Kind == AegisDiagnosticEventKind.ApplicationHang);
        var memory = chains.Any(item => item.Id.Contains("browser-ram", StringComparison.OrdinalIgnoreCase)) || anomalies.Any(item => item.Metric.Contains("Ram", StringComparison.OrdinalIgnoreCase));
        var startup = chains.Any(item => item.Id.Contains("startup", StringComparison.OrdinalIgnoreCase));
        if (!crash || (!memory && !startup))
        {
            return;
        }

        insights.Add(new AegisCrossModuleInsight(
            "insight.crash-memory-startup",
            "Crashes may be amplified by startup and memory pressure",
            "Troubleshooter-style crash symptoms, optimizer startup degradation, and monitoring memory pressure overlap.",
            ["automatic-troubleshooter", "smart-pc-optimizer", "monitoring"],
            ["Crash or hang signal present", memory ? "Memory pressure present" : "Memory signal absent", startup ? "Startup degradation present" : "Startup signal absent"],
            "A persistent background app or browser workload may be increasing pressure before crashes.",
            "Use process ownership mapping, startup origin review, and memory workflow before any cleanup or repair.",
            memory && startup ? 88 : 78));
    }

    private static void AddGamingThermalInsight(
        List<AegisCrossModuleInsight> insights,
        IReadOnlyList<AegisRootCauseChain> chains,
        IReadOnlyList<AegisReliabilityPattern> patterns,
        IReadOnlyList<AegisRealtimeEvent> events)
    {
        var gaming = chains.Any(item => item.Id.Contains("gaming", StringComparison.OrdinalIgnoreCase) || item.Id.Contains("gpu", StringComparison.OrdinalIgnoreCase));
        var thermal = patterns.Any(item => item.Id.Contains("thermal", StringComparison.OrdinalIgnoreCase)) || events.Any(item => item.Kind == AegisDiagnosticEventKind.ThermalSpike);
        if (!gaming || !thermal)
        {
            return;
        }

        insights.Add(new AegisCrossModuleInsight(
            "insight.gaming-thermal",
            "Gaming instability overlaps with thermal pressure",
            "Gaming, monitoring, and reliability models agree that thermals should be addressed before performance tuning.",
            ["gaming-module", "monitoring", "reliability"],
            ["Gaming chain present", "Thermal event or deterioration pattern present"],
            "Thermal pressure may be causing throttling, crashes, or frame pacing instability.",
            "Run thermal audit and reversible Gaming Launch Workflow; avoid aggressive background changes until temperature is stable.",
            86));
    }

    private static void AddUpdateSecurityInsight(List<AegisCrossModuleInsight> insights, IReadOnlyList<AegisRootCauseChain> chains, IReadOnlyList<AegisAssistedRecommendation> recommendations)
    {
        var update = chains.Any(item => item.Id.Contains("update", StringComparison.OrdinalIgnoreCase));
        var repair = recommendations.Any(item => item.Category == "Repair" && !item.Ignored);
        if (!update || !repair)
        {
            return;
        }

        insights.Add(new AegisCrossModuleInsight(
            "insight.update-security",
            "Update failures may affect security posture",
            "Repair recommendations and update/service correlations indicate patch reliability should be prioritized.",
            ["diagnostics", "repair", "security"],
            ["Windows Update chain present", "Repair recommendation active"],
            "Update dependencies may be blocking security and runtime updates.",
            "Use layered update repair flow: validate services, isolate error code, simulate cache repair, execute with confirmation, verify.",
            84));
    }

    private static void AddStorageStartupInsight(List<AegisCrossModuleInsight> insights, IReadOnlyList<AegisRootCauseChain> chains, IReadOnlyList<AegisAnomaly> anomalies)
    {
        var storage = anomalies.Any(item => item.Metric.Contains("Disk", StringComparison.OrdinalIgnoreCase));
        var startup = chains.Any(item => item.Id.Contains("startup-disk", StringComparison.OrdinalIgnoreCase));
        if (!storage && !startup)
        {
            return;
        }

        insights.Add(new AegisCrossModuleInsight(
            "insight.storage-startup",
            "Startup performance depends on storage pressure",
            "Startup and storage signals overlap, so cleanup alone is not enough without launch-source mapping.",
            ["optimizer", "storage-intelligence", "monitoring"],
            [startup ? "Startup disk chain present" : "Startup chain absent", storage ? "Disk anomaly present" : "Disk anomaly absent"],
            "Startup items, logon tasks, and disk pressure may be forming a boot-time bottleneck.",
            "Create a snapshot, compare startup drift, and simulate delayed launch before changing entries.",
            startup && storage ? 88 : 74));
    }
}
