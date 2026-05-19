using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Diagnostics;

public sealed class AdvancedRootCauseAnalysisService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AdvancedRootCauseAnalysisService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string CasesFile => Path.Combine(_paths.Analysis, "advanced-root-cause-cases.json");

    public async Task<IReadOnlyList<AegisAdvancedRootCauseCase>> AnalyzeAsync(
        IEnumerable<AegisRealtimeEvent> events,
        IEnumerable<AegisReliabilityPattern> reliabilityPatterns,
        IEnumerable<AegisBehaviorInsight> behaviorInsights,
        IEnumerable<AegisDeviceAgingSignal> agingSignals,
        IReadOnlyDictionary<string, double> signals,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var cases = new List<AegisAdvancedRootCauseCase>();
        var eventList = events.ToList();
        var patterns = reliabilityPatterns.ToList();
        var behavior = behaviorInsights.ToList();

        if (Value(signals, "DriverWarningCount") > 0 || patterns.Any(item => item.Category.Contains("driver", StringComparison.OrdinalIgnoreCase)))
        {
            cases.Add(Case(
                "Driver instability correlation",
                "Recent driver warnings or reliability patterns are aligned with instability.",
                "Driver-related events can explain crashes, resets, and gaming instability better than cleanup actions.",
                [AegisRootCauseEvidenceKind.DriverChange, AegisRootCauseEvidenceKind.Log, AegisRootCauseEvidenceKind.Crash],
                eventList.Select(item => item.Id).Concat(patterns.Select(item => item.Id)).Take(6),
                "Open driver/runtime mapping and collect a technician bundle before changing drivers.",
                86,
                true));
        }

        if (Value(signals, "FailedUpdateCount") > 0 || Value(signals, "ServiceCorruptionSignals") > 0)
        {
            cases.Add(Case(
                "Update and service corruption chain",
                "Failed updates overlap with service corruption signals.",
                "Windows Update, component store, or service state should be validated before recommending optimization.",
                [AegisRootCauseEvidenceKind.WindowsUpdate, AegisRootCauseEvidenceKind.ServiceFailure, AegisRootCauseEvidenceKind.Log],
                eventList.Select(item => item.Id).Take(6),
                "Use repair workflow validation for Windows Update, SFC, and DISM guidance.",
                88,
                true));
        }

        if (agingSignals.Any(item => item.Kind == AegisDeviceAgingKind.ThermalDegradation && item.RiskScore >= 70)
            || eventList.Any(item => item.Kind == AegisDiagnosticEventKind.ThermalSpike))
        {
            cases.Add(Case(
                "Thermal instability chain",
                "Thermal events align with performance or crash risk.",
                "Heat can cause throttling, hangs, and game instability. Aegis should avoid aggressive tuning.",
                [AegisRootCauseEvidenceKind.ThermalEvent, AegisRootCauseEvidenceKind.Crash, AegisRootCauseEvidenceKind.WorkloadShift],
                eventList.Select(item => item.Id).Concat(agingSignals.Select(item => item.Id)).Take(6),
                "Switch to thermal-aware monitoring and suggest hardware-safe diagnostics.",
                84,
                false));
        }

        if (behavior.Any(item => item.Title.Contains("memory pressure", StringComparison.OrdinalIgnoreCase)))
        {
            cases.Add(Case(
                "Memory pressure behavior chain",
                "Recurring RAM pressure is connected to behavior trends.",
                "Background process load or browser sessions are likely better targets than generic cleanup.",
                [AegisRootCauseEvidenceKind.Log, AegisRootCauseEvidenceKind.WorkloadShift],
                behavior.Select(item => item.Id),
                "Rank startup, browser, and background recommendations above low-impact cleanup.",
                80,
                false));
        }

        if (cases.Count == 0)
        {
            cases.Add(Case(
                "No dominant root cause",
                "No strong multi-source instability chain is active.",
                "Aegis should continue passive analysis instead of inventing risky fixes.",
                [AegisRootCauseEvidenceKind.Log],
                [],
                "Keep collecting local signals and show only low-risk recommendations.",
                64,
                false));
        }

        await _store.WriteAsync(CasesFile, cases, cancellationToken);
        return cases;
    }

    private static AegisAdvancedRootCauseCase Case(
        string title,
        string cause,
        string summary,
        IReadOnlyList<AegisRootCauseEvidenceKind> evidenceKinds,
        IEnumerable<string> correlatedSignals,
        string nextStep,
        int confidence,
        bool confirmation)
    {
        return new AegisAdvancedRootCauseCase(Guid.NewGuid().ToString("N"), title, cause, summary, evidenceKinds, correlatedSignals.ToList(), nextStep, confidence, confirmation);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
