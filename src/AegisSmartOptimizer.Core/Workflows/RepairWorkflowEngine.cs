using AegisSmartOptimizer.Core.Contracts;
using AegisSmartOptimizer.Core.Logging;

namespace AegisSmartOptimizer.Core.Workflows;

public sealed class RepairWorkflowEngine
{
    private readonly AegisStructuredLogger _logger;

    public RepairWorkflowEngine(AegisStructuredLogger logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<RepairWorkflowDefinition> GetBuiltInWorkflows()
    {
        return
        [
            new RepairWorkflowDefinition(
                "workflow.windows-update-cache",
                "Windows Update Cache Repair",
                "Validate update services, safely stop them, clear the update download cache, restart services, and verify update readiness.",
                "Administrator",
                [
                    new RepairWorkflowStep("validate", "Validate services", WorkflowStepKind.Validate, "Check Windows Update service state before any action.", "Get-Service wuauserv,bits", false, false),
                    new RepairWorkflowStep("execute", "Clear update cache", WorkflowStepKind.Execute, "Clear SoftwareDistribution Download cache after service stop.", "Clear-WindowsUpdateCache", true, true),
                    new RepairWorkflowStep("verify", "Verify update service", WorkflowStepKind.Verify, "Confirm Windows Update services are running again.", "Get-Service wuauserv,bits", false, false),
                    new RepairWorkflowStep("rollback", "Rollback service state", WorkflowStepKind.Rollback, "Restore captured service state if verification fails.", "Restore-ServiceState", false, true)
                ]),
            new RepairWorkflowDefinition(
                "workflow.network-stack",
                "Network Stack Repair",
                "Validate adapters, flush DNS, reset Winsock when approved, and verify name resolution.",
                "Administrator for Winsock reset",
                [
                    new RepairWorkflowStep("validate", "Validate network state", WorkflowStepKind.Validate, "Capture adapter and DNS state.", "Get-NetAdapter; ipconfig /displaydns", false, false),
                    new RepairWorkflowStep("execute", "Flush DNS", WorkflowStepKind.Execute, "Clear resolver cache.", "ipconfig /flushdns", true, false),
                    new RepairWorkflowStep("verify", "Verify resolution", WorkflowStepKind.Verify, "Confirm DNS query path is healthy.", "Resolve-DnsName microsoft.com", false, false)
                ]),
            new RepairWorkflowDefinition(
                "workflow.system-files",
                "System File Health Repair",
                "Run SFC and DISM in a controlled validate-execute-verify sequence with full console capture.",
                "Administrator",
                [
                    new RepairWorkflowStep("validate", "Check component store", WorkflowStepKind.Validate, "Run DISM scan health before repair.", "DISM /Online /Cleanup-Image /ScanHealth", true, false),
                    new RepairWorkflowStep("execute", "Restore component store", WorkflowStepKind.Execute, "Run DISM restore health with user approval.", "DISM /Online /Cleanup-Image /RestoreHealth", true, false),
                    new RepairWorkflowStep("verify", "Verify system files", WorkflowStepKind.Verify, "Run SFC verify after DISM.", "sfc /verifyonly", true, false)
                ])
        ];
    }

    public async Task<RepairWorkflowRun> RunAsync(RepairWorkflowDefinition workflow, Func<RepairWorkflowStep, CancellationToken, Task<RepairStepResult>> executor, CancellationToken cancellationToken = default)
    {
        await _logger.InitializeAsync(cancellationToken);
        var started = DateTimeOffset.Now;
        var results = new List<RepairStepResult>();
        var status = OperationStatus.Completed;
        var correlationId = Guid.NewGuid().ToString("N");

        await _logger.WriteAsync(LogKind.Repair, workflow.Name, OperationSeverity.Info, $"Starting workflow {workflow.Name}.", correlationId, cancellationToken: cancellationToken);

        foreach (var step in workflow.Steps.Where(s => s.Kind != WorkflowStepKind.Rollback))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await executor(step, cancellationToken);
            results.Add(result);
            await _logger.WriteAsync(LogKind.Repair, workflow.Name, result.Status == OperationStatus.Completed ? OperationSeverity.Info : OperationSeverity.Warning, $"{step.Name}: {result.Status}", correlationId, cancellationToken: cancellationToken);

            if (result.Status != OperationStatus.Completed)
            {
                status = OperationStatus.Failed;
                var rollbackStep = workflow.Steps.FirstOrDefault(s => s.Kind == WorkflowStepKind.Rollback);
                if (rollbackStep is not null)
                {
                    results.Add(await executor(rollbackStep, cancellationToken));
                    status = OperationStatus.RolledBack;
                }

                break;
            }
        }

        return new RepairWorkflowRun(Guid.NewGuid().ToString("N"), workflow.Id, status, results, started, DateTimeOffset.Now);
    }
}
