using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Profiles;

public sealed class AdvancedDeviceProfileService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AdvancedDeviceProfileService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string ProfilesFile => Path.Combine(_paths.Devices, "advanced-device-profiles.json");

    public async Task<IReadOnlyList<AegisAdvancedDeviceProfile>> BuildAsync(
        IEnumerable<AegisEnvironmentSignal> environment,
        IEnumerable<AegisDeviceInsight> insights,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var profiles = Defaults().Select(profile => Adapt(profile, environment, insights)).ToList();
        await _store.WriteAsync(ProfilesFile, profiles, cancellationToken);
        return profiles;
    }

    private static AegisAdvancedDeviceProfile Adapt(
        AegisAdvancedDeviceProfile profile,
        IEnumerable<AegisEnvironmentSignal> environment,
        IEnumerable<AegisDeviceInsight> insights)
    {
        var adjustments = profile.EnvironmentalAdjustments.ToList();
        if (environment.Any(item => item.Kind == AegisEnvironmentSignalKind.PowerSource && item.Status.Contains("Battery", StringComparison.OrdinalIgnoreCase)))
        {
            adjustments.Add("Battery detected: lower background frequency and prefer conservative automation.");
        }

        if (environment.Any(item => item.Kind == AegisEnvironmentSignalKind.ThermalLoad && item.Status.Contains("High", StringComparison.OrdinalIgnoreCase)))
        {
            adjustments.Add("High thermal load: pause heavy diagnostics and prefer thermal review.");
        }

        if (insights.Any(item => item.Kind == AegisInsightKind.StorageForecast))
        {
            adjustments.Add("Storage forecast active: prioritize storage reporting before deep scans.");
        }

        return profile with { EnvironmentalAdjustments = adjustments.Distinct(StringComparer.OrdinalIgnoreCase).ToList() };
    }

    private static IReadOnlyList<AegisAdvancedDeviceProfile> Defaults()
    {
        return
        [
            Profile(AegisAdvancedProfileKind.Gaming, "Gaming", "Prioritizes frame pacing, thermal stability, overlays, and reversible clean launch behavior.", ["Gaming and thermal insights move up.", "Storage cleanup stays preview-only."], Sensitivity("cpu", 1.1, "gpu", 1.35, "network", 1.15), ["Pause background scans during game windows.", "Require confirmation before closing apps.", "Restore power profile after exit."], ["External display hints increase GPU monitoring."]),
            Profile(AegisAdvancedProfileKind.Streaming, "Streaming", "Balances game/render load with network, encoder, audio, and overlay reliability.", ["Network and GPU encoder signals move up.", "Audio/service failures become higher priority."], Sensitivity("network", 1.35, "gpu", 1.2, "memory", 1.15), ["Avoid maintenance during active stream profile.", "Prefer notification over automatic action."], ["Limited network lowers update workflow priority."]),
            Profile(AegisAdvancedProfileKind.EditingRendering, "Editing / Rendering", "Optimizes for sustained CPU/GPU load, disk throughput, thermal headroom, and driver stability.", ["Thermal and storage throughput insights move up.", "Driver resets become critical."], Sensitivity("thermal", 1.35, "storage", 1.25, "driver", 1.25), ["Delay cleanup while render load is active.", "Preserve rollback before runtime changes."], ["Docked mode can permit workstation monitoring."]),
            Profile(AegisAdvancedProfileKind.DevelopmentWorkstation, "Development Workstation", "Keeps runtimes, local services, containers, SDKs, and memory-heavy tools understandable.", ["Runtime diagnostics and service ownership move up.", "Avoid disabling developer services automatically."], Sensitivity("memory", 1.25, "runtime", 1.3, "service", 1.2), ["Recommend, never force, service changes.", "Prefer diagnostic bundles for recurring launch blockers."], ["Plugged-in mode allows deeper runtime inventory."]),
            Profile(AegisAdvancedProfileKind.LaptopBatteryPreservation, "Laptop Battery Preservation", "Reduces background load and favors battery, thermal, and power-plan safety.", ["Power and thermal signals move up.", "Gaming optimization becomes conservative."], Sensitivity("battery", 1.4, "thermal", 1.25, "background", 1.25), ["Delay nonessential scans on battery.", "Prefer reminders over active workflows."], ["Battery mode lowers automation intensity."]),
            Profile(AegisAdvancedProfileKind.LowResourceOptimization, "Low-Resource Optimization", "Prioritizes RAM relief, startup discipline, disk pressure, and lightweight recommendations.", ["Memory, startup, and disk pressure move up.", "Visualization remains lightweight."], Sensitivity("memory", 1.45, "startup", 1.35, "storage", 1.2), ["Use quick scans first.", "Recommend startup audit before repair workflows."], ["Low storage increases cleanup-report priority."])
        ];
    }

    private static AegisAdvancedDeviceProfile Profile(
        AegisAdvancedProfileKind kind,
        string name,
        string purpose,
        IReadOnlyList<string> biases,
        IReadOnlyDictionary<string, double> sensitivity,
        IReadOnlyList<string> automation,
        IReadOnlyList<string> adjustments)
    {
        return new AegisAdvancedDeviceProfile(kind, name, purpose, biases, sensitivity, automation, adjustments);
    }

    private static IReadOnlyDictionary<string, double> Sensitivity(string key1, double value1, string key2, double value2, string key3, double value3)
    {
        return new Dictionary<string, double> { [key1] = value1, [key2] = value2, [key3] = value3 };
    }
}
