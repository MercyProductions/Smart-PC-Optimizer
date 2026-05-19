using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Launcher;

public sealed class AegisModuleRegistry
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AegisModuleRegistry(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string ModulesFile => Path.Combine(_paths.Modules, "modules.json");
    private string StateFile => Path.Combine(_paths.Modules, "module-state.json");

    public async Task<IReadOnlyList<AegisModuleManifest>> LoadModulesAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var modules = await _store.ReadAsync<List<AegisModuleManifest>>(ModulesFile, cancellationToken);
        var defaults = DefaultModules();
        if (modules is { Count: > 0 })
        {
            var merged = defaults
                .Concat(modules.Where(module => defaults.All(defaultModule => !defaultModule.Id.Equals(module.Id, StringComparison.OrdinalIgnoreCase))))
                .ToList();

            await _store.WriteAsync(ModulesFile, merged, cancellationToken);
            return merged;
        }

        await _store.WriteAsync(ModulesFile, defaults, cancellationToken);
        return defaults;
    }

    public async Task<IReadOnlyList<AegisModuleRuntimeState>> LoadStatesAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var modules = await LoadModulesAsync(cancellationToken);
        var states = await _store.ReadAsync<List<AegisModuleRuntimeState>>(StateFile, cancellationToken) ?? [];
        var merged = modules.Select(module =>
        {
            var existing = states.FirstOrDefault(s => s.ModuleId == module.Id);
            if (existing is not null)
            {
                return existing.Version.Equals(module.Version, StringComparison.OrdinalIgnoreCase)
                    ? existing
                    : existing with { Version = module.Version };
            }

            var installed = module.Id == "smart-pc-optimizer";
            return new AegisModuleRuntimeState(
                module.Id,
                installed ? AegisModuleState.Installed : AegisModuleState.NotInstalled,
                DateTimeOffset.Now,
                module.Version,
                installed ? "Available as local module." : "Reserved integration slot.",
                installed ? 92 : 0);
        }).ToList();

        await _store.WriteAsync(StateFile, merged, cancellationToken);
        return merged;
    }

    public async Task SyncStateAsync(AegisModuleRuntimeState state, CancellationToken cancellationToken = default)
    {
        var states = (await LoadStatesAsync(cancellationToken)).ToList();
        var index = states.FindIndex(s => s.ModuleId == state.ModuleId);
        if (index >= 0)
        {
            states[index] = state;
        }
        else
        {
            states.Add(state);
        }

        await _store.WriteAsync(StateFile, states, cancellationToken);
    }

    private static List<AegisModuleManifest> DefaultModules()
    {
        return
        [
            new AegisModuleManifest("smart-pc-optimizer", "Smart PC Optimizer", AegisModuleKind.Optimizer, "0.12.0", Path.Combine("Modules", "SmartPCOptimizer", "AegisSmartOptimizer.exe"), "Aegis Core Service", true, true, true, ["cleanup", "monitoring", "repair", "gaming", "reports", "correlation", "knowledge-graph", "reliability", "maintenance-center", "runtime-core", "event-bus", "command-center", "plugin-sdk", "device-model", "passive-intelligence", "stability-analytics", "technician-mode", "platform-layers", "data-layer", "release-validation", "autonomous-maintenance", "workload-awareness", "behavior-model", "automation-studio", "offline-intelligence"]),
            new AegisModuleManifest("automatic-troubleshooter", "Automatic Troubleshooter", AegisModuleKind.Troubleshooter, "planned", "AegisAutomaticTroubleshooter.exe", string.Empty, false, true, true, ["launch-blockers", "runtimes", "repair"]),
            new AegisModuleManifest("network-tools", "Network Tools", AegisModuleKind.Network, "planned", "AegisNetworkTools.exe", string.Empty, false, true, true, ["dns", "latency", "adapter-health"]),
            new AegisModuleManifest("monitoring-tools", "Monitoring Tools", AegisModuleKind.Monitoring, "planned", "AegisMonitoringTools.exe", string.Empty, true, true, true, ["telemetry", "alerts", "dashboards"]),
            new AegisModuleManifest("future-utilities", "Future Utilities", AegisModuleKind.FutureUtility, "reserved", string.Empty, string.Empty, false, false, true, ["plugin-host"])
        ];
    }
}
