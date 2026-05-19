using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Architecture;

public sealed class PlatformArchitectureService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PlatformArchitectureService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string LayersFile => Path.Combine(_paths.Architecture, "platform-layers.json");
    private string ContractsFile => Path.Combine(_paths.Architecture, "service-contracts.json");

    public async Task<IReadOnlyList<AegisPlatformLayerDefinition>> LoadLayersAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var layers = DefaultLayers();
        await _store.WriteAsync(LayersFile, layers, cancellationToken);
        return layers;
    }

    public async Task<IReadOnlyList<AegisServiceContract>> LoadContractsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var contracts = DefaultContracts();
        await _store.WriteAsync(ContractsFile, contracts, cancellationToken);
        return contracts;
    }

    private static IReadOnlyList<AegisPlatformLayerDefinition> DefaultLayers()
    {
        return
        [
            Layer(AegisPlatformLayerKind.Ui, "Aegis.UI / Aegis.Launcher", "WPF frontend, dashboards, visualization controls, and user workflows.", ["WPF screens", "visual controls", "user commands"], ["system mutation", "direct diagnostics", "data schema ownership"], ["Aegis.Core", "Aegis.Shared"]),
            Layer(AegisPlatformLayerKind.Core, "Aegis.Core", "Shared runtime, IPC contracts, state management, event routing, behavior intelligence, prioritization, and command center composition.", ["runtime", "messages", "state snapshots", "event bus", "behavior insights", "priority ranking"], ["plugin execution", "privileged repair"], ["Aegis.Shared"]),
            Layer(AegisPlatformLayerKind.Diagnostics, "Aegis.Diagnostics", "System scanning, event analysis, stability analysis, root-cause analysis, and hardware diagnostics.", ["diagnostic findings", "event interpretation", "hardware analysis", "root-cause cases"], ["long-running monitoring", "UI rendering"], ["Aegis.Shared"]),
            Layer(AegisPlatformLayerKind.Monitoring, "Aegis.Monitoring", "Live telemetry, performance tracking, trend analysis, workload awareness, aging models, budgets, and polling policy.", ["telemetry sampling policy", "trend budgets", "passive collection", "workload signals", "aging signals"], ["repair execution", "UI workflows"], ["Aegis.Shared"]),
            Layer(AegisPlatformLayerKind.Automation, "Aegis.Automation", "Scheduled workflows, autonomous maintenance, visual automation studio, rules, orchestration, task throttling, and maintenance planning.", ["workflow plans", "rule execution", "maintenance orchestration", "automation studio", "autonomous decisions"], ["elevated repair execution", "plugin trust decisions"], ["Aegis.Shared"]),
            Layer(AegisPlatformLayerKind.Repair, "Aegis.Repair", "Repair workflows, rollback systems, validation systems, and recovery strategy.", ["repair validation", "rollback chain planning", "safe execution gates"], ["telemetry collection", "UI dashboards"], ["Aegis.Shared"]),
            Layer(AegisPlatformLayerKind.Plugins, "Aegis.Plugins", "SDK, plugin loading, capability registration, and isolation metadata.", ["plugin contracts", "capability registry", "trust metadata"], ["core state mutation", "silent elevation"], ["Aegis.Shared"]),
            Layer(AegisPlatformLayerKind.Data, "Aegis.Data", "SQLite stores, structured schemas, migrations, integrity checks, and query boundaries.", ["metrics", "health history", "logs", "trends", "recommendations", "repair history", "snapshots", "autonomous operations"], ["business decisions", "UI workflow logic"], ["Aegis.Shared"])
        ];
    }

    private static IReadOnlyList<AegisServiceContract> DefaultContracts()
    {
        return
        [
            Contract("contract.runtime.event-bus", AegisServiceContractKind.EventRouting, "Runtime Event Bus", "Aegis.Core", ["AegisInternalMessage", "AegisEventEnvelope"], ["acknowledgement", "event log"], ["platform.event.published"], ["message id required", "source layer must be known"]),
            Contract("contract.ipc.command", AegisServiceContractKind.Ipc, "IPC Command Contract", "Aegis.Core", ["command name", "payload", "permission token"], ["accepted", "rejected", "deferred"], ["platform.command.received"], ["UI cannot request elevated work without explicit boundary"]),
            Contract("contract.monitoring.telemetry", AegisServiceContractKind.Monitoring, "Telemetry Collection Contract", "Aegis.Monitoring", ["polling policy", "budget"], ["AegisTelemetryRecord"], ["monitoring.sample.created"], ["idle CPU and memory budgets must be declared"]),
            Contract("contract.diagnostics.findings", AegisServiceContractKind.Diagnostics, "Diagnostic Finding Contract", "Aegis.Diagnostics", ["device model", "telemetry", "events"], ["AegisHealthSignal", "AegisFailureCluster"], ["diagnostics.finding.created"], ["finding must include evidence and safe next step"]),
            Contract("contract.automation.workflow", AegisServiceContractKind.Automation, "Automation Workflow Contract", "Aegis.Automation", ["trigger", "conditions", "rollback requirement"], ["workflow plan", "deferred action"], ["automation.workflow.queued"], ["state-changing steps require confirmation unless user setting explicitly allows"]),
            Contract("contract.automation.autonomous-maintenance", AegisServiceContractKind.Automation, "Autonomous Maintenance Contract", "Aegis.Automation", ["workload signal", "behavior insight", "device pressure"], ["AegisAutonomousMaintenanceDecision"], ["automation.maintenance.decision"], ["never auto-delete or repair without explicit user approval"]),
            Contract("contract.monitoring.workload-awareness", AegisServiceContractKind.Monitoring, "Workload Awareness Contract", "Aegis.Monitoring", ["passive telemetry", "environment signal"], ["AegisWorkloadSignal", "AegisDeviceAgingSignal"], ["monitoring.workload.detected"], ["workload classification must throttle rather than interrupt sensitive sessions"]),
            Contract("contract.diagnostics.root-cause", AegisServiceContractKind.Diagnostics, "Advanced Root Cause Contract", "Aegis.Diagnostics", ["events", "driver changes", "updates", "app installs", "thermal events"], ["AegisAdvancedRootCauseCase"], ["diagnostics.root-cause.created"], ["probable cause must include evidence and confidence"]),
            Contract("contract.repair.validation", AegisServiceContractKind.Repair, "Repair Validation Contract", "Aegis.Repair", ["repair flow", "rollback chain"], ["validation result", "alternate workflow"], ["repair.validation.completed"], ["rollback path must be preserved before risky repair"]),
            Contract("contract.plugin.registration", AegisServiceContractKind.Plugin, "Plugin Capability Contract", "Aegis.Plugins", ["manifest", "signature metadata", "permissions"], ["capability registration", "trust decision"], ["plugin.capability.registered"], ["signed or explicit trusted-local plugin required"]),
            Contract("contract.data.migration", AegisServiceContractKind.Data, "Data Migration Contract", "Aegis.Data", ["schema version", "migration list"], ["migration result", "integrity status"], ["data.migration.applied"], ["migration must be idempotent"])
        ];
    }

    private static AegisPlatformLayerDefinition Layer(AegisPlatformLayerKind kind, string project, string responsibility, IReadOnlyList<string> owns, IReadOnlyList<string> mustNotOwn, IReadOnlyList<string> dependencies)
    {
        return new AegisPlatformLayerDefinition(kind, project, responsibility, owns, mustNotOwn, dependencies);
    }

    private static AegisServiceContract Contract(
        string id,
        AegisServiceContractKind kind,
        string name,
        string owner,
        IReadOnlyList<string> inputs,
        IReadOnlyList<string> outputs,
        IReadOnlyList<string> events,
        IReadOnlyList<string> rules)
    {
        return new AegisServiceContract(id, kind, name, owner, inputs, outputs, events, rules);
    }
}
