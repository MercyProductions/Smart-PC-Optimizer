using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.RuntimeCore;

public sealed class AegisRuntimeCore
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AegisRuntimeCore(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string RuntimeStatusFile => Path.Combine(_paths.Runtime, "runtime-core-status.json");

    public async Task<AegisRuntimeCoreStatus> BuildStatusAsync(
        IEnumerable<AegisModuleRuntimeState> modules,
        AegisSystemStateSnapshot state,
        IEnumerable<AegisSecureBoundary> boundaries,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var moduleList = modules.ToList();
        var boundaryList = boundaries.ToList();
        var components = BuildComponents(moduleList, state, boundaryList);
        var health = Math.Clamp((int)Math.Round((state.OverallDeviceHealth + components.Average(component => Score(component.State))) / 2), 0, 100);
        var overall = components.Any(component => component.State == AegisRuntimeComponentState.Blocked)
            ? AegisRuntimeComponentState.Blocked
            : components.Any(component => component.State is AegisRuntimeComponentState.Degraded or AegisRuntimeComponentState.RequiresElevation)
                ? AegisRuntimeComponentState.Degraded
                : AegisRuntimeComponentState.Online;

        var status = new AegisRuntimeCoreStatus(
            "aegis.runtime.local",
            DateTimeOffset.Now,
            "0.12.0",
            overall,
            health,
            components,
            moduleList.Select(module => module.ModuleId).ToList(),
            boundaryList.Select(boundary => $"{boundary.Kind}: {boundary.Validation}").ToList());

        await _store.WriteAsync(RuntimeStatusFile, status, cancellationToken);
        return status;
    }

    public async Task<AegisRuntimeCoreStatus?> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<AegisRuntimeCoreStatus>(RuntimeStatusFile, cancellationToken);
    }

    private static IReadOnlyList<AegisRuntimeComponentStatus> BuildComponents(
        IReadOnlyList<AegisModuleRuntimeState> modules,
        AegisSystemStateSnapshot state,
        IReadOnlyList<AegisSecureBoundary> boundaries)
    {
        return
        [
            Component(AegisRuntimeCapability.Monitoring, AegisRuntimeComponentState.Online, "Aegis.Core", $"Device health {state.OverallDeviceHealth}", "BackgroundService"),
            Component(AegisRuntimeCapability.Diagnostics, StateForScore(state.Scores.FirstOrDefault(score => score.Kind == AegisReliabilityScoreKind.Stability)?.Score ?? 100), "Aegis.Diagnostics", "Reliability and diagnostic models available.", "ValidationLayer"),
            Component(AegisRuntimeCapability.Automation, AegisRuntimeComponentState.Online, "Aegis.Core.Automation", "Rules and workflows are recommendation-first.", "BackgroundService"),
            Component(AegisRuntimeCapability.PluginManagement, boundaries.Any(boundary => boundary.Kind == AegisSecureBoundaryKind.Plugin && boundary.Isolated) ? AegisRuntimeComponentState.Online : AegisRuntimeComponentState.Degraded, "Aegis.Plugins", "Plugin catalog and SDK contracts loaded.", "Plugin"),
            Component(AegisRuntimeCapability.Scheduling, AegisRuntimeComponentState.Online, "Aegis.Core.Scheduler", "Local scheduler definitions loaded.", "BackgroundService"),
            Component(AegisRuntimeCapability.EventRouting, AegisRuntimeComponentState.Online, "Aegis.Core.EventBus", "Persistent local pub/sub event log available.", "Ipc"),
            Component(AegisRuntimeCapability.PermissionsHandling, boundaries.Any(boundary => boundary.RequiresElevation) ? AegisRuntimeComponentState.RequiresElevation : AegisRuntimeComponentState.Online, "Aegis.Core.Security", "Boundaries describe UI, service, elevated, plugin, and repair separation.", "ValidationLayer"),
            Component(AegisRuntimeCapability.Logging, AegisRuntimeComponentState.Online, "Aegis.Shared.Storage", "JSON and platform-local logs available.", "BackgroundService"),
            Component(AegisRuntimeCapability.HealthScoring, modules.Any(module => module.State == AegisModuleState.Error) ? AegisRuntimeComponentState.Degraded : AegisRuntimeComponentState.Online, "Aegis.Core.Reliability", "Reliability and system-state scores computed.", "ValidationLayer")
        ];
    }

    private static AegisRuntimeComponentStatus Component(
        AegisRuntimeCapability capability,
        AegisRuntimeComponentState state,
        string owner,
        string evidence,
        string boundary)
    {
        return new AegisRuntimeComponentStatus(capability, state, owner, evidence, boundary, DateTimeOffset.Now);
    }

    private static AegisRuntimeComponentState StateForScore(int score)
    {
        return score >= 75 ? AegisRuntimeComponentState.Online : AegisRuntimeComponentState.Degraded;
    }

    private static int Score(AegisRuntimeComponentState state)
    {
        return state switch
        {
            AegisRuntimeComponentState.Online => 100,
            AegisRuntimeComponentState.Starting => 85,
            AegisRuntimeComponentState.RequiresElevation => 75,
            AegisRuntimeComponentState.Degraded => 65,
            AegisRuntimeComponentState.Blocked => 30,
            _ => 0
        };
    }
}
