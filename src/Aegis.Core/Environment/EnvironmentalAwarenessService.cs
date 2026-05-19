using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Environmental;

public sealed class EnvironmentalAwarenessService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public EnvironmentalAwarenessService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string EnvironmentFile => Path.Combine(_paths.Environment, "environment-signals.json");

    public async Task<IReadOnlyList<AegisEnvironmentSignal>> DetectAsync(IReadOnlyDictionary<string, double> signals, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var detected = new List<AegisEnvironmentSignal>
        {
            Signal(AegisEnvironmentSignalKind.PowerSource, Value(signals, "OnBattery") > 0 ? "Battery" : "Plugged in or unknown", "Power source comes from local signal hints.", Value(signals, "OnBattery") > 0 ? "Use battery-preservation profile and delay heavy scans." : "Normal maintenance timing is allowed.", 70),
            Signal(AegisEnvironmentSignalKind.ThermalLoad, ThermalStatus(signals), "Thermal load inferred from CPU/GPU temperature hints and throttle signals.", ThermalAdjustment(signals), 65),
            Signal(AegisEnvironmentSignalKind.StoragePressure, Value(signals, "DiskFreePercent") < 15 ? "Low storage" : "Storage comfortable", $"System drive free space is {Value(signals, "DiskFreePercent"):0.#}%.", Value(signals, "DiskFreePercent") < 15 ? "Prefer cleanup recommendations before deep scans." : "Storage does not constrain automation.", 80),
            Signal(AegisEnvironmentSignalKind.NetworkLimit, Value(signals, "NetworkLimited") > 0 ? "Limited network" : "Network unconstrained or unknown", "Network limitation is inferred locally and never contacts cloud services.", Value(signals, "NetworkLimited") > 0 ? "Avoid update-heavy workflows until connectivity improves." : "Network-sensitive diagnostics can remain available.", 55),
            Signal(AegisEnvironmentSignalKind.ExternalDisplay, Value(signals, "ExternalDisplayCount") > 0 ? $"{Value(signals, "ExternalDisplayCount"):0} external display hints" : "No external display hint", "Display topology is a lightweight local hint.", Value(signals, "ExternalDisplayCount") > 0 ? "Gaming and editing profiles should account for GPU/display load." : "No display-specific adjustment needed.", 45),
            Signal(AegisEnvironmentSignalKind.DockedMode, Value(signals, "DockedLaptopMode") > 0 ? "Docked laptop mode" : "Undocked or desktop", "Docking state is a local profile hint.", Value(signals, "DockedLaptopMode") > 0 ? "Prefer workstation monitoring sensitivity." : "Use default device profile behavior.", 45)
        };

        await _store.WriteAsync(EnvironmentFile, detected, cancellationToken);
        return detected;
    }

    private static AegisEnvironmentSignal Signal(AegisEnvironmentSignalKind kind, string status, string evidence, string adjustment, int confidence)
    {
        return new AegisEnvironmentSignal($"environment.{kind.ToString().ToLowerInvariant()}", DateTimeOffset.Now, kind, status, evidence, adjustment, confidence);
    }

    private static string ThermalStatus(IReadOnlyDictionary<string, double> signals)
    {
        var max = Math.Max(Value(signals, "CpuTemperatureCelsius"), Value(signals, "GpuTemperatureCelsius"));
        return max >= 85 ? "High thermal load" : max >= 75 || Value(signals, "PowerThrottleSignals") > 0 ? "Elevated thermal load" : "No thermal pressure";
    }

    private static string ThermalAdjustment(IReadOnlyDictionary<string, double> signals)
    {
        var max = Math.Max(Value(signals, "CpuTemperatureCelsius"), Value(signals, "GpuTemperatureCelsius"));
        return max >= 85 ? "Pause background scans and recommend thermal review." : max >= 75 ? "Lower monitoring and maintenance intensity." : "No thermal adjustment needed.";
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
