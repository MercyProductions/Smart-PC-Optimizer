using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Repair;

public sealed class RepairValidationPolicyService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public RepairValidationPolicyService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string PolicyFile => Path.Combine(_paths.Recovery, "repair-validation-policy.json");

    public async Task<IReadOnlyList<AegisRepairIntelligenceItem>> ValidateAsync(
        IEnumerable<AegisLayeredRepairFlow> repairFlows,
        IEnumerable<AegisRollbackChain> rollbackChains,
        IEnumerable<AegisStateValidationResult> stateValidation,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var rollbackReady = rollbackChains.Any(chain => chain.Status.Contains("Ready", StringComparison.OrdinalIgnoreCase) || chain.Status.Contains("Available", StringComparison.OrdinalIgnoreCase));
        var items = repairFlows.Select(flow => new AegisRepairIntelligenceItem(
            $"repair-policy.{flow.Id}",
            rollbackReady ? AegisRepairIntelligenceKind.ResultValidation : AegisRepairIntelligenceKind.RollbackPreserved,
            flow.Name,
            rollbackReady ? "Rollback is available for this repair flow." : "Rollback should be created before this repair flow executes.",
            stateValidation.Any(result => !result.IsValid) ? "Resolve state validation issues before repair execution." : "Run validate and simulate stages before execution.",
            rollbackReady,
            rollbackReady ? 86 : 70)).ToList();

        if (items.Count == 0)
        {
            items.Add(new AegisRepairIntelligenceItem("repair-policy.no-active-flow", AegisRepairIntelligenceKind.ResultValidation, "Repair policy", "No active repair flow requires validation.", "Keep rollback-first policy enabled.", rollbackReady, 76));
        }

        await _store.WriteAsync(PolicyFile, items, cancellationToken);
        return items;
    }
}
