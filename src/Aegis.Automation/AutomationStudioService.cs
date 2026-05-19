using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Automation;

public sealed class AutomationStudioService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AutomationStudioService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string WorkflowsFile => Path.Combine(_paths.Automation, "automation-studio-workflows.json");

    public async Task<IReadOnlyList<AegisAutomationStudioWorkflow>> LoadOrCreateAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var existing = await _store.ReadAsync<List<AegisAutomationStudioWorkflow>>(WorkflowsFile, cancellationToken);
        if (existing is { Count: > 0 })
        {
            return existing;
        }

        var workflows = new List<AegisAutomationStudioWorkflow>
        {
            StorageWorkflow(),
            GamingWorkflow()
        };
        await _store.WriteAsync(WorkflowsFile, workflows, cancellationToken);
        return workflows;
    }

    public IReadOnlyList<AegisAutomationStudioWorkflow> Evaluate(
        IEnumerable<AegisAutomationStudioWorkflow> workflows,
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisWorkloadSignal> workloads)
    {
        var activeGaming = workloads.Any(item => item.Kind == AegisWorkloadKind.Gaming && item.IsActive);
        var lowDisk = Value(signals, "DiskFreePercent") < 10;
        return workflows.Select(workflow =>
        {
            var enabled = workflow.Id switch
            {
                "studio.storage-low-space" => lowDisk,
                "studio.gaming-launch" => activeGaming,
                _ => workflow.Enabled
            };

            return workflow with { Enabled = enabled };
        }).ToList();
    }

    private static AegisAutomationStudioWorkflow StorageWorkflow()
    {
        var nodes = new List<AegisAutomationStudioNode>
        {
            Node("storage.condition", AegisAutomationStudioNodeKind.Condition, "IF disk free space < 10%", "Read-only storage pressure condition.", false, false),
            Node("storage.notify", AegisAutomationStudioNodeKind.Action, "Notify user", "Raise a local alert with the storage risk.", false, false),
            Node("storage.scan", AegisAutomationStudioNodeKind.Action, "Run safe scan", "Generate cleanup preview only.", true, false),
            Node("storage.export", AegisAutomationStudioNodeKind.Export, "Export storage report", "Create a local report for review.", false, false)
        };

        return new AegisAutomationStudioWorkflow(
            "studio.storage-low-space",
            "Low Disk Space Review",
            "IF disk space drops below 10% THEN notify, preview cleanup, and export report.",
            nodes,
            [
                Edge("storage.condition", "storage.notify", "Threshold met", "Alert only."),
                Edge("storage.notify", "storage.scan", "User opens recommendation", "No deletion."),
                Edge("storage.scan", "storage.export", "Preview generated", "Local report.")
            ],
            false,
            "Every storage action is preview-first and requires approval before cleanup.");
    }

    private static AegisAutomationStudioWorkflow GamingWorkflow()
    {
        var nodes = new List<AegisAutomationStudioNode>
        {
            Node("gaming.condition", AegisAutomationStudioNodeKind.Condition, "IF gaming app launches", "Detected by workload awareness.", false, false),
            Node("gaming.profile", AegisAutomationStudioNodeKind.Action, "Enable gaming profile", "Switch recommendations and monitoring sensitivity.", true, true),
            Node("gaming.pause", AegisAutomationStudioNodeKind.Action, "Pause maintenance", "Delay scans and cleanup while gaming.", false, false),
            Node("gaming.restore", AegisAutomationStudioNodeKind.RollbackCheckpoint, "Restore after exit", "Return previous profile and maintenance state.", false, true)
        };

        return new AegisAutomationStudioWorkflow(
            "studio.gaming-launch",
            "Gaming Launch Guard",
            "IF a gaming workload launches THEN protect latency and restore afterwards.",
            nodes,
            [
                Edge("gaming.condition", "gaming.profile", "Game active", "Create reversible profile checkpoint."),
                Edge("gaming.profile", "gaming.pause", "Profile accepted", "Pause non-critical work."),
                Edge("gaming.pause", "gaming.restore", "Game exits", "Restore prior state.")
            ],
            false,
            "Profile changes are reversible and maintenance is paused, not forced.");
    }

    private static AegisAutomationStudioNode Node(string id, AegisAutomationStudioNodeKind kind, string label, string detail, bool confirm, bool rollback)
    {
        return new AegisAutomationStudioNode(id, kind, label, detail, confirm, rollback);
    }

    private static AegisAutomationStudioEdge Edge(string source, string target, string condition, string preview)
    {
        return new AegisAutomationStudioEdge(Guid.NewGuid().ToString("N"), source, target, condition, preview);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
