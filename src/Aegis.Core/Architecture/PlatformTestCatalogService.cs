using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Architecture;

public sealed class PlatformTestCatalogService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PlatformTestCatalogService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string TestsFile => Path.Combine(_paths.Tests, "test-scenarios.json");

    public async Task<IReadOnlyList<AegisTestScenario>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var scenarios = new List<AegisTestScenario>
        {
            Scenario(AegisTestScenarioKind.Unit, "Contracts remain serializable", "Aegis.Shared", "Create representative Phase 12 records and verify required fields.", "Records construct without null coupling.", true),
            Scenario(AegisTestScenarioKind.Integration, "Event-driven workflow routing", "Aegis.Core", "Publish an internal message through the API gateway and validate the contract id.", "Malformed messages are rejected; valid messages are queued.", true),
            Scenario(AegisTestScenarioKind.FailureSimulation, "Corrupt store recovery", "Aegis.Data", "Simulate a missing table or failed migration state.", "Integrity status blocks release and suggests rebuild from snapshots.", false),
            Scenario(AegisTestScenarioKind.Rollback, "Rollback required before risky repair", "Aegis.Repair", "Evaluate repair flow without ready rollback chains.", "Repair policy preserves rollback-first gate.", true),
            Scenario(AegisTestScenarioKind.RepairValidation, "Layered repair validation", "Aegis.Repair", "Run validate and simulate stages before execution.", "Repair can proceed only with confirmation and rollback metadata.", true),
            Scenario(AegisTestScenarioKind.PerformanceRegression, "Idle overhead budget", "Aegis.Monitoring", "Evaluate polling interval under battery, thermal, and RAM pressure.", "Polling interval backs off before Aegis becomes the problem.", true),
            Scenario(AegisTestScenarioKind.Integration, "Autonomous maintenance workload guard", "Aegis.Automation", "Evaluate gaming and low-disk signals through workload awareness and maintenance planning.", "Gaming delays noncritical maintenance and low disk cleanup requires confirmation.", true),
            Scenario(AegisTestScenarioKind.Integration, "Automation Studio safety model", "Aegis.Automation", "Activate low-disk visual workflow and validate preview-first cleanup behavior.", "Workflow enables without destructive actions.", true)
        };

        await _store.WriteAsync(TestsFile, scenarios, cancellationToken);
        return scenarios;
    }

    private static AegisTestScenario Scenario(AegisTestScenarioKind kind, string name, string target, string scenario, string expected, bool automated)
    {
        return new AegisTestScenario($"test.{kind}.{name}".Replace(" ", "-", StringComparison.OrdinalIgnoreCase).ToLowerInvariant(), kind, name, target, scenario, expected, automated);
    }
}
