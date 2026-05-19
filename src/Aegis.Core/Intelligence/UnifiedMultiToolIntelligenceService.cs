using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Intelligence;

public sealed class UnifiedMultiToolIntelligenceService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public UnifiedMultiToolIntelligenceService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string SignalsFile => Path.Combine(_paths.Intelligence, "unified-multi-tool-signals.json");

    public async Task<IReadOnlyList<AegisUnifiedEcosystemSignal>> CorrelateAsync(
        IEnumerable<AegisModuleRuntimeState> moduleStates,
        IEnumerable<AegisCrossModuleInsight> crossModuleInsights,
        IEnumerable<AegisAdvancedRootCauseCase> rootCauseCases,
        IEnumerable<AegisSmartPriorityItem> priorities,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var states = moduleStates.ToList();
        var ecosystemSignals = new List<AegisUnifiedEcosystemSignal>();

        foreach (var insight in crossModuleInsights)
        {
            ecosystemSignals.Add(Signal(
                AegisEcosystemSignalKind.Monitoring,
                string.Join(", ", insight.SourceModules),
                insight.Title,
                insight.Summary,
                insight.SuggestedCoordination,
                insight.ConfidenceScore));
        }

        foreach (var rootCause in rootCauseCases.Where(item => item.ConfidenceScore >= 80))
        {
            ecosystemSignals.Add(Signal(
                AegisEcosystemSignalKind.Troubleshooter,
                "Aegis diagnostics",
                rootCause.Title,
                rootCause.PlainEnglishSummary,
                rootCause.RecommendedNextStep,
                rootCause.ConfidenceScore));
        }

        foreach (var priority in priorities.Take(4))
        {
            ecosystemSignals.Add(Signal(
                AegisEcosystemSignalKind.Optimizer,
                priority.Source,
                priority.Title,
                priority.WhyRankedHere,
                priority.SuggestedAction,
                priority.PriorityScore));
        }

        if (states.Any(item => item.State == AegisModuleState.Error || item.State == AegisModuleState.NeedsUpdate))
        {
            ecosystemSignals.Add(Signal(
                AegisEcosystemSignalKind.FutureUtility,
                "Aegis launcher",
                "Module state needs attention",
                "One or more modules reported an error or update-needed state.",
                "Use launcher module management before running advanced automation.",
                78));
        }

        if (ecosystemSignals.Count == 0)
        {
            ecosystemSignals.Add(Signal(
                AegisEcosystemSignalKind.Monitoring,
                "Aegis platform",
                "Ecosystem context is quiet",
                "No cross-module conflict is currently visible.",
                "Continue local passive analysis.",
                62));
        }

        await _store.WriteAsync(SignalsFile, ecosystemSignals, cancellationToken);
        return ecosystemSignals;
    }

    private static AegisUnifiedEcosystemSignal Signal(
        AegisEcosystemSignalKind kind,
        string source,
        string summary,
        string context,
        string action,
        int confidence)
    {
        return new AegisUnifiedEcosystemSignal(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, source, summary, context, action, Math.Clamp(confidence, 0, 100));
    }
}
