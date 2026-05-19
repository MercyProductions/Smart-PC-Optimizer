using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Simulation;

public sealed class OptimizationSimulationEngine
{
    public IReadOnlyList<AegisOptimizationProjection> Simulate(IEnumerable<AegisAssistedRecommendation> recommendations, IReadOnlyDictionary<string, double> signals)
    {
        var projections = new List<AegisOptimizationProjection>();
        foreach (var recommendation in recommendations.Where(rec => !rec.Ignored).Take(8))
        {
            projections.Add(Project(recommendation, signals));
        }

        if (projections.Count == 0)
        {
            projections.Add(new AegisOptimizationProjection(
                "projection.no-action",
                "No optimization required",
                "Current profile does not have enough correlated evidence for an action.",
                "System remains unchanged.",
                "0 MB, 0 seconds, no risk",
                "High",
                "None",
                false,
                ["Aegis only projects changes when a recommendation has evidence."]));
        }

        return projections;
    }

    private static AegisOptimizationProjection Project(AegisAssistedRecommendation recommendation, IReadOnlyDictionary<string, double> signals)
    {
        if (recommendation.Category == "Startup")
        {
            var startupApps = Value(signals, "StartupAppCount");
            var slowdown = Value(signals, "StartupSlowdownSeconds");
            var expectedSeconds = Math.Clamp(startupApps * 0.35, 1, Math.Max(1, slowdown * 0.6));
            return Projection(recommendation, $"Startup apps: {startupApps:0}, boot delay: {slowdown:0.#}s", $"Expected startup delay reduction: {expectedSeconds:0.#}s", $"{expectedSeconds:0.#} seconds faster sign-in", ["Only nonessential entries are modeled.", "Disable is reversible through rollback records."]);
        }

        if (recommendation.Category == "Memory")
        {
            var ram = Value(signals, "RamUsagePercent");
            var browserGb = Value(signals, "BrowserRamBytes") / 1024d / 1024d / 1024d;
            var savings = Math.Clamp(browserGb * 0.25, 0.25, 3);
            return Projection(recommendation, $"RAM usage: {ram:0.#}%, browser memory: {browserGb:0.0} GB", $"Expected browser workload reduction: {savings:0.0} GB", $"{savings:0.0} GB RAM relief", ["Projection assumes sleeping tabs or extension cleanup.", "No saved passwords or user files are touched."]);
        }

        if (recommendation.Category == "Gaming")
        {
            var background = Value(signals, "BackgroundProcessCount");
            var overlays = Value(signals, "OverlayConflictCount");
            var relief = Math.Clamp(background * 0.08 + overlays * 0.5, 1, 8);
            return Projection(recommendation, $"Background processes: {background:0}, overlays: {overlays:0}", $"Expected active background load reduction: {relief:0.#} processes-equivalent", "Lower stutter risk during game launch", ["Only user-approved apps are included.", "Power plan and app suppression are checkpointed."]);
        }

        if (recommendation.Category == "Repair")
        {
            return Projection(recommendation, "Update dependencies show correlated failure evidence.", "Repair workflow can verify services, cache state, SFC, and DISM results.", "Higher update reliability after verified repair", ["Repair steps require confirmation.", "Console output is captured in-app."]);
        }

        if (recommendation.Category == "Stability")
        {
            return Projection(recommendation, "Driver and crash evidence are correlated.", "Guidance reduces guesswork and avoids incorrect driver changes.", "Reduced crash recurrence risk after targeted vendor diagnostics", ["No driver is downloaded automatically.", "Rollback is recommended before vendor changes."]);
        }

        return Projection(recommendation, "Correlated issue is present.", "Preview mode shows expected impact before any action.", "Targeted maintenance with reversible checkpoints", ["Prediction is local and rule-based."]);
    }

    private static AegisOptimizationProjection Projection(AegisAssistedRecommendation recommendation, string before, string after, string impact, IReadOnlyList<string> assumptions)
    {
        return new AegisOptimizationProjection(
            $"projection.{recommendation.Id}",
            recommendation.Title,
            before,
            after,
            impact,
            recommendation.ImpactScore >= 25 ? "Medium" : "High",
            recommendation.RiskLevel,
            recommendation.RequiresConfirmation,
            assumptions);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
