using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Reliability;

public sealed class AdvancedRepairIntelligenceEngine
{
    public IReadOnlyList<AegisLayeredRepairFlow> BuildFlows(IEnumerable<AegisReliabilityPattern> patterns, AegisSystemStateSnapshot snapshot)
    {
        var flows = new List<AegisLayeredRepairFlow>();
        foreach (var pattern in patterns)
        {
            flows.Add(BuildFlow(pattern));
        }

        if (flows.Count == 0)
        {
            flows.Add(new AegisLayeredRepairFlow(
                "repair.preventive-maintenance-review",
                "Preventive Maintenance Review",
                "No urgent repair pattern detected.",
                [
                    Stage(1, AegisRepairStageKind.ValidateIssue, "Confirm the current state is stable.", "No repair impact expected.", "Read-only checks only.", "System state remains healthy.", "No rollback required.", "Ready"),
                    Stage(2, AegisRepairStageKind.VerifyResult, "Record a healthy checkpoint.", "Health score remains unchanged.", "Write local summary only.", "Maintenance Center shows no urgent repair.", "Remove advisory item if needed.", "Ready")
                ],
                false,
                false,
                "No rollback needed for read-only review.",
                ["This flow is advisory and does not change Windows."]));
        }

        return flows.OrderByDescending(flow => flow.Stages.Count(stage => stage.Status == "Ready")).ThenBy(flow => flow.Name).ToList();
    }

    private static AegisLayeredRepairFlow BuildFlow(AegisReliabilityPattern pattern)
    {
        return new AegisLayeredRepairFlow(
            $"repair.{pattern.Id}",
            $"{pattern.Title} Repair Flow",
            pattern.Evidence,
            [
                Stage(1, AegisRepairStageKind.ValidateIssue, "Validate the issue with current telemetry and event evidence.", "Expected repair value depends on repeated evidence.", "Read-only validation, no system changes.", "Issue remains present in latest snapshot.", "No rollback required.", "Ready"),
                Stage(2, AegisRepairStageKind.IsolateCause, "Map the issue to owner process, service, driver, startup entry, or hardware area.", "Narrower cause means lower repair risk.", "Use knowledge graph and diagnostic workflow output.", "Cause is linked to one or more graph nodes.", "Discard cause map if confidence drops.", "Ready"),
                Stage(3, AegisRepairStageKind.SimulateImpact, "Preview likely improvement and side effects before action.", "Simulation estimates benefit without changing state.", "Generate projection only.", "User can compare before and after estimate.", "No rollback required.", "Ready"),
                Stage(4, AegisRepairStageKind.ExecuteSafely, "Apply only the narrow confirmed repair with consent.", "Repair should address the isolated cause.", "Requires confirmation and checkpoint if state changes.", "Action log and restore record are created.", "Use rollback chain if verification fails.", "Confirmation Required"),
                Stage(5, AegisRepairStageKind.VerifyResult, "Verify the repair actually improved the score or event trend.", "Expected score improvement must be measurable.", "Read-only post-check.", "Reliability score, events, and logs are compared.", "Undo action if result is worse.", "Ready"),
                Stage(6, AegisRepairStageKind.RollbackIfNeeded, "Rollback only when verification fails or user requests undo.", "Rollback should restore prior known state.", "Use checkpoint and rollback chain.", "Original settings and logs are restored.", "Escalate to diagnostic bundle if rollback fails.", "Ready")
            ],
            pattern.Category is "Stability" or "Storage" or "Security",
            true,
            "Use the latest recovery checkpoint, restore changed services/startup/power settings, and re-run verification.",
            [
                "No broad registry cleaning.",
                "No auto driver downloads.",
                "No user files are deleted.",
                "Every state-changing step requires confirmation."
            ]);
    }

    private static AegisLayeredRepairStage Stage(
        int order,
        AegisRepairStageKind kind,
        string purpose,
        string simulation,
        string safeExecution,
        string verification,
        string rollback,
        string status)
    {
        return new AegisLayeredRepairStage(order, kind, purpose, simulation, safeExecution, verification, rollback, status);
    }
}
