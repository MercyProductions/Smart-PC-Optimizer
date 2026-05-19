using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Automation;

public sealed class AdvancedAutomationWorkflowEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AdvancedAutomationWorkflowEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string WorkflowsFile => Path.Combine(_paths.Automation, "advanced-workflows.json");

    public async Task<IReadOnlyList<AegisAdvancedAutomationWorkflow>> LoadOrCreateAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var workflows = await _store.ReadAsync<List<AegisAdvancedAutomationWorkflow>>(WorkflowsFile, cancellationToken);
        if (workflows is { Count: > 0 })
        {
            return workflows;
        }

        workflows =
        [
            new AegisAdvancedAutomationWorkflow(
                "workflow.gaming-launch",
                "Gaming Launch Workflow",
                "User starts an approved game profile.",
                [
                    Step(1, AegisAutomationStepKind.EnableProfile, "Enable Gaming Stability profile", "smart-pc-optimizer", "Profile switch is reversible.", true, true),
                    Step(2, AegisAutomationStepKind.PauseBackgroundScans, "Pause background scans", "runtime", "Maintenance work is paused while game is active.", false, false),
                    Step(3, AegisAutomationStepKind.SwitchPowerPlan, "Switch power plan", "smart-pc-optimizer", "Previous power plan is checkpointed.", true, true),
                    Step(4, AegisAutomationStepKind.ReduceOverlays, "Reduce approved overlays", "gaming-module", "Only user-approved overlays are included.", true, true),
                    Step(5, AegisAutomationStepKind.LaunchMonitoringProfile, "Launch game monitoring profile", "monitoring", "Thermal and frame-stability telemetry is tracked.", false, false),
                    Step(6, AegisAutomationStepKind.WaitForExit, "Wait for game exit", "runtime", "No repair action occurs while game is running.", false, false),
                    Step(7, AegisAutomationStepKind.RestoreState, "Restore previous state", "runtime", "Power plan, scans, and overlays are restored.", false, true)
                ],
                false,
                true,
                "Every state-changing step has preview, confirmation, and rollback checkpoints.",
                "Available as disabled template."),
            new AegisAdvancedAutomationWorkflow(
                "workflow.crash-diagnostic-package",
                "Repeated Crash Diagnostic Package",
                "Repeated crash or hang signals are detected.",
                [
                    Step(1, AegisAutomationStepKind.NotifyUser, "Notify user", "notification-center", "Explains what will be collected.", false, false),
                    Step(2, AegisAutomationStepKind.GenerateDiagnosticPackage, "Generate diagnostic bundle", "diagnostics", "Local-only bundle includes logs, event summaries, and runtime map.", true, false),
                    Step(3, AegisAutomationStepKind.RestoreState, "Return to monitoring", "runtime", "No system state is changed.", false, false)
                ],
                true,
                true,
                "Read-only bundle generation; user reviews before sharing.",
                "Ready.")
        ];

        await _store.WriteAsync(WorkflowsFile, workflows, cancellationToken);
        return workflows;
    }

    public IReadOnlyList<AegisAdvancedAutomationWorkflow> Evaluate(IEnumerable<AegisAdvancedAutomationWorkflow> workflows, AegisSystemStateSnapshot state, IEnumerable<AegisCrossModuleInsight> insights)
    {
        var insightList = insights.ToList();
        return workflows.Select(workflow =>
        {
            var shouldRecommend = workflow.Id == "workflow.gaming-launch"
                ? insightList.Any(item => item.Id.Contains("gaming", StringComparison.OrdinalIgnoreCase))
                : state.ActiveRisks.Any(risk => risk.Contains("crash", StringComparison.OrdinalIgnoreCase) || risk.Contains("stability", StringComparison.OrdinalIgnoreCase));

            return workflow with
            {
                LastResult = shouldRecommend
                    ? "Recommended as preview-only workflow. User confirmation required before state changes."
                    : workflow.LastResult
            };
        }).ToList();
    }

    private static AegisAdvancedAutomationStep Step(
        int order,
        AegisAutomationStepKind kind,
        string name,
        string targetModule,
        string preview,
        bool confirmation,
        bool checkpoint)
    {
        return new AegisAdvancedAutomationStep(order, kind, name, targetModule, preview, confirmation, checkpoint);
    }
}
