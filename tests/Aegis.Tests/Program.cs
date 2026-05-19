using Aegis.Automation;
using Aegis.Core.Api;
using Aegis.Core.Architecture;
using Aegis.Core.Behavior;
using Aegis.Core.Intelligence;
using Aegis.Core.Offline;
using Aegis.Core.Optimization;
using Aegis.Data;
using Aegis.Diagnostics;
using Aegis.Monitoring;
using Aegis.Repair;
using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

var root = Path.Combine(Path.GetTempPath(), "AegisPhase12Tests", Guid.NewGuid().ToString("N"));
var paths = new AegisPaths(root);
var store = new JsonFileStore();
var failures = new List<string>();

await CheckAsync("architecture contracts", async () =>
{
    var architecture = new PlatformArchitectureService(paths, store);
    var layers = await architecture.LoadLayersAsync();
    var contracts = await architecture.LoadContractsAsync();
    Require(layers.Count >= 8, "Expected independent platform layers.");
    Require(contracts.Any(contract => contract.Kind == AegisServiceContractKind.Data), "Expected data service contract.");
});

await CheckAsync("internal api gateway validation", async () =>
{
    var architecture = new PlatformArchitectureService(paths, store);
    var contracts = await architecture.LoadContractsAsync();
    var gateway = new InternalApiGateway(paths, store);
    var message = await gateway.EnqueueAsync(AegisInternalMessageKind.Command, "Aegis.UI", "Aegis.Core", "contract.ipc.command", new Dictionary<string, string> { ["command"] = "refresh" });
    Require(gateway.ValidateMessage(message, contracts).Count == 0, "Valid message should pass contract validation.");
});

await CheckAsync("sqlite data migrations", async () =>
{
    var data = new PlatformDataStore(paths);
    var descriptor = await data.EnsureCreatedAsync();
    Require(descriptor.IntegrityStatus == "Healthy", "SQLite store should initialize healthy.");
    Require(descriptor.Tables.Contains("repair_history"), "Repair history table should exist.");
    Require(descriptor.Tables.Contains("autonomous_decisions"), "Autonomous decisions table should exist.");
    Require(descriptor.SchemaVersion >= 4, "Phase 12 schema should be applied.");
});

await CheckAsync("performance backoff", async () =>
{
    var policies = new PerformancePolicyService(paths, store);
    await policies.LoadPoliciesAsync();
    var interval = policies.RecommendPollingInterval(new Dictionary<string, double> { ["OnBattery"] = 1, ["RamUsagePercent"] = 92 });
    Require(interval >= TimeSpan.FromSeconds(30), "Battery/high pressure polling should back off.");
});

await CheckAsync("automation orchestration", async () =>
{
    var policy = new MaintenanceOrchestrationPolicyService(paths, store);
    var decisions = await policy.PlanAsync([], new Dictionary<string, double> { ["DiskFreePercent"] = 9 }, []);
    Require(decisions.Any(decision => decision.RequiresUserApproval), "Low storage maintenance should require user approval.");
});

await CheckAsync("repair rollback gate", async () =>
{
    var repair = new RepairValidationPolicyService(paths, store);
    var flow = new AegisLayeredRepairFlow("flow.test", "Test Repair", "Synthetic issue", [], false, true, "Create checkpoint", []);
    var decisions = await repair.ValidateAsync([flow], [], []);
    Require(decisions.Any(item => !item.RollbackPreserved), "Repair without rollback should be blocked by policy.");
});

await CheckAsync("workload awareness protects gaming", async () =>
{
    var workload = new WorkloadAwarenessService(paths, store);
    var signals = await workload.DetectAsync(new Dictionary<string, double>
    {
        ["OverlayConflictCount"] = 1,
        ["RamUsagePercent"] = 64,
        ["DiskFreePercent"] = 35
    });

    Require(signals.Any(item => item.Kind == AegisWorkloadKind.Gaming), "Gaming workload should be detected.");
});

await CheckAsync("autonomous maintenance delays sensitive workload", async () =>
{
    var workloadSignal = new AegisWorkloadSignal("workload.test", DateTimeOffset.Now, AegisWorkloadKind.Gaming, "Gaming", "Synthetic test", true, 71, "Light polling", "Pause maintenance");
    var engine = new AutonomousMaintenanceEngine(paths, store);
    var decisions = await engine.PlanAsync(new Dictionary<string, double> { ["DiskFreePercent"] = 8 }, [workloadSignal], []);
    Require(decisions.Any(item => item.Kind == AegisMaintenanceDecisionKind.DelayForWorkload), "Gaming should delay noncritical maintenance.");
    Require(decisions.Any(item => item.RequiresConfirmation), "Low disk cleanup should still require user approval.");
});

await CheckAsync("behavior and dynamic optimization stay safe", async () =>
{
    var workloadSignal = new AegisWorkloadSignal("workload.idle", DateTimeOffset.Now, AegisWorkloadKind.Idle, "Idle", "Synthetic test", true, 30, "Normal polling", "Safe scan allowed");
    var behavior = new SystemBehaviorEngine(paths, store);
    var model = await behavior.AnalyzeAsync(new Dictionary<string, double>
    {
        ["BootTimeSeconds"] = 52,
        ["RamUsagePercent"] = 88,
        ["BackgroundProcessCount"] = 140
    }, [workloadSignal]);

    Require(model.Insights.Any(item => item.Title.Contains("memory pressure", StringComparison.OrdinalIgnoreCase)), "Memory pressure insight should be generated.");

    var dynamic = new DynamicOptimizationLayer(paths, store);
    var plans = await dynamic.BuildAsync(new Dictionary<string, double> { ["DiskFreePercent"] = 9, ["RamUsagePercent"] = 88, ["BackgroundProcessCount"] = 140 }, [workloadSignal], model.Insights, []);
    Require(plans.Any(item => item.RequiresConfirmation && item.SafetyBoundary.Contains("Never auto-delete", StringComparison.OrdinalIgnoreCase)), "Storage pressure optimization should remain approval-first.");
});

await CheckAsync("advanced root cause finds update chain", async () =>
{
    var service = new AdvancedRootCauseAnalysisService(paths, store);
    var cases = await service.AnalyzeAsync([], [], [], [], new Dictionary<string, double>
    {
        ["FailedUpdateCount"] = 2,
        ["ServiceCorruptionSignals"] = 1
    });

    Require(cases.Any(item => item.Title.Contains("Update", StringComparison.OrdinalIgnoreCase)), "Failed updates should produce an update/service root cause case.");
});

await CheckAsync("automation studio activates low disk workflow", async () =>
{
    var studio = new AutomationStudioService(paths, store);
    var templates = await studio.LoadOrCreateAsync();
    var evaluated = studio.Evaluate(templates, new Dictionary<string, double> { ["DiskFreePercent"] = 7 }, []);
    Require(evaluated.Any(item => item.Id == "studio.storage-low-space" && item.Enabled), "Low disk workflow should activate.");
    Require(evaluated.First(item => item.Id == "studio.storage-low-space").SafetyModel.Contains("preview", StringComparison.OrdinalIgnoreCase), "Storage workflow should be preview-first.");
});

await CheckAsync("long term health and priority ranking", async () =>
{
    var aging = new LongTermDeviceHealthModel(paths, store);
    var agingSignals = await aging.AnalyzeAsync(new Dictionary<string, double> { ["RamUsagePercent"] = 91 }, []);
    Require(agingSignals.Any(item => item.Kind == AegisDeviceAgingKind.MemoryPressureGrowth), "High RAM pressure should feed long-term health model.");

    var prioritizer = new SmartPrioritizationService(paths, store);
    var priorities = await prioritizer.RankAsync([], [], agingSignals, []);
    Require(priorities.First().PriorityScore >= 70, "Aging risk should become a ranked priority.");
});

await CheckAsync("offline capabilities are local first", async () =>
{
    var offline = new OfflineCapabilityService(paths, store);
    var capabilities = await offline.LoadAsync();
    Require(capabilities.Count >= 5, "Expected offline capability matrix.");
    Require(capabilities.All(item => item.AvailableOffline), "Phase 12 capabilities should be offline-ready.");
});

if (failures.Count > 0)
{
    Console.Error.WriteLine("Aegis Phase 12 tests failed:");
    foreach (var failure in failures)
    {
        Console.Error.WriteLine($"- {failure}");
    }

    return 1;
}

Console.WriteLine("Aegis Phase 12 test harness passed.");
return 0;

async Task CheckAsync(string name, Func<Task> test)
{
    try
    {
        await test();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception ex)
    {
        failures.Add($"{name}: {ex.Message}");
    }
}

static void Require(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
