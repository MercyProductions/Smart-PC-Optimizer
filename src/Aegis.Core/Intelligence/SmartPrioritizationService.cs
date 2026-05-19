using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Intelligence;

public sealed class SmartPrioritizationService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public SmartPrioritizationService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string PrioritiesFile => Path.Combine(_paths.Intelligence, "smart-priorities.json");

    public async Task<IReadOnlyList<AegisSmartPriorityItem>> RankAsync(
        IEnumerable<AegisAdvancedRootCauseCase> rootCauseCases,
        IEnumerable<AegisDynamicOptimizationPlan> optimizationPlans,
        IEnumerable<AegisDeviceAgingSignal> agingSignals,
        IEnumerable<AegisAutonomousMaintenanceDecision> maintenanceDecisions,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var priorities = new List<AegisSmartPriorityItem>();

        priorities.AddRange(rootCauseCases.Select(item => Priority(
            AegisPriorityKind.LikelyInstabilityCause,
            item.Title,
            "Root cause analysis",
            item.ProbableCause,
            item.RecommendedNextStep,
            item.ConfidenceScore,
            item.RequiresConfirmation)));

        priorities.AddRange(agingSignals.Select(item => Priority(
            AegisPriorityKind.UrgentRisk,
            item.Area,
            "Long-term health model",
            item.Forecast,
            item.PreventativeAction,
            item.RiskScore,
            true)));

        priorities.AddRange(optimizationPlans.Select(item => Priority(
            AegisPriorityKind.EffectiveOptimization,
            item.Target,
            "Dynamic optimization",
            item.RecommendedAdjustment,
            item.SafetyBoundary,
            item.ExpectedImpactScore,
            item.RequiresConfirmation)));

        priorities.AddRange(maintenanceDecisions.Select(item => Priority(
            AegisPriorityKind.HighestImpact,
            item.Title,
            "Autonomous maintenance",
            item.Reason,
            item.WorkloadGuard,
            item.ConfidenceScore,
            item.RequiresConfirmation)));

        var ranked = priorities
            .OrderByDescending(item => item.PriorityScore)
            .ThenBy(item => item.RequiresConfirmation)
            .Take(12)
            .ToList();

        await _store.WriteAsync(PrioritiesFile, ranked, cancellationToken);
        return ranked;
    }

    private static AegisSmartPriorityItem Priority(
        AegisPriorityKind kind,
        string title,
        string source,
        string why,
        string action,
        int score,
        bool confirmation)
    {
        return new AegisSmartPriorityItem(Guid.NewGuid().ToString("N"), kind, title, source, why, action, Math.Clamp(score, 0, 100), confirmation);
    }
}
