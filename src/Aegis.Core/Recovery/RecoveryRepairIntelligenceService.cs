using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Recovery;

public sealed class RecoveryRepairIntelligenceService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public RecoveryRepairIntelligenceService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string RepairIntelligenceFile => Path.Combine(_paths.Recovery, "repair-intelligence.json");

    public async Task<IReadOnlyList<AegisRepairIntelligenceItem>> AnalyzeAsync(
        IEnumerable<AegisLayeredRepairFlow> repairFlows,
        IEnumerable<AegisRollbackChain> rollbackChains,
        IEnumerable<AegisReliabilityLearningRecord> learningRecords,
        IEnumerable<AegisReliabilityPattern> patterns,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var items = new List<AegisRepairIntelligenceItem>();
        var rollbackAvailable = rollbackChains.Any(chain => chain.Status.Contains("Ready", StringComparison.OrdinalIgnoreCase) || chain.Status.Contains("Available", StringComparison.OrdinalIgnoreCase));

        items.AddRange(repairFlows.Select(flow => new AegisRepairIntelligenceItem(
            $"repair.validation.{flow.Id}",
            AegisRepairIntelligenceKind.ResultValidation,
            flow.Name,
            $"Repair flow has {flow.Stages.Count} validation/simulation/execution/verification stages.",
            "Run validation and simulation before any execution stage.",
            rollbackAvailable || flow.RollbackPlan.Length > 0,
            flow.RequiresConfirmation ? 84 : 72)));

        items.AddRange(learningRecords
            .Where(record => record.Outcome == AegisLearningOutcome.FixFailed)
            .Select(record => new AegisRepairIntelligenceItem(
                $"repair.failed.{record.Id}",
                AegisRepairIntelligenceKind.FailedRepairDetected,
                record.Subject,
                record.Evidence,
                "Suggest an alternate workflow and preserve rollback chain before retry.",
                rollbackAvailable,
                88)));

        items.AddRange(patterns
            .Where(pattern => pattern.RiskScore >= 75)
            .Select(pattern => new AegisRepairIntelligenceItem(
                $"repair.alternate.{pattern.Id}",
                AegisRepairIntelligenceKind.AlternateWorkflow,
                pattern.Title,
                pattern.Evidence,
                pattern.PreventionAction,
                rollbackAvailable,
                pattern.RiskScore)));

        if (rollbackAvailable)
        {
            items.Add(new AegisRepairIntelligenceItem(
                "repair.rollback.preserved",
                AegisRepairIntelligenceKind.RollbackPreserved,
                "Rollback center",
                "Rollback chains are available before guided repair execution.",
                "Keep preserving checkpoints before repair or profile workflows.",
                true,
                90));
        }

        var result = items
            .GroupBy(item => $"{item.Kind}.{item.RelatedRepair}", StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderByDescending(item => item.ConfidenceScore)
            .Take(80)
            .ToList();

        await _store.WriteAsync(RepairIntelligenceFile, result, cancellationToken);
        return result;
    }
}
