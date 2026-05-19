using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Monitoring;

public sealed class LongTermDeviceHealthModel
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public LongTermDeviceHealthModel(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string AgingFile => Path.Combine(_paths.Reliability, "long-term-device-aging.json");

    public async Task<IReadOnlyList<AegisDeviceAgingSignal>> AnalyzeAsync(
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisPerformanceBaseline> baselines,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var aging = new List<AegisDeviceAgingSignal>();

        if (Value(signals, "SsdWearPercent") > 0)
        {
            aging.Add(Signal(AegisDeviceAgingKind.SsdWear, "Storage", "SSD wear is now observable.", $"SMART wear estimate {Value(signals, "SsdWearPercent"):0.#}%.", "Forecast depends on future samples.", "Recommend backup posture and storage health report.", Score(Value(signals, "SsdWearPercent"), 60, 90)));
        }

        var thermal = Math.Max(Value(signals, "CpuTemperatureCelsius"), Value(signals, "GpuTemperatureCelsius"));
        if (thermal >= 75)
        {
            aging.Add(Signal(AegisDeviceAgingKind.ThermalDegradation, "Thermals", "Thermal headroom is shrinking.", $"Observed peak thermal signal {thermal:0.#} C.", "Repeated samples could indicate cooling degradation.", "Use thermal-aware maintenance and suggest dust/airflow review.", Score(thermal, 75, 90)));
        }

        var boot = Value(signals, "BootTimeSeconds");
        var bootBaseline = baselines.FirstOrDefault(item => item.Metric == "BootTimeSeconds")?.NormalValue ?? 35;
        if (boot > bootBaseline * 1.2)
        {
            aging.Add(Signal(AegisDeviceAgingKind.StartupSlowdown, "Startup", "Startup is slower than the baseline.", $"Boot estimate {boot:0.#}s vs baseline {bootBaseline:0.#}s.", "If this trend continues, startup bloat is likely accumulating.", "Run startup audit preview and correlate recent installs.", Score((boot / Math.Max(1, bootBaseline) - 1) * 100, 20, 60)));
        }

        if (Value(signals, "BatteryWearPercent") >= 20)
        {
            aging.Add(Signal(AegisDeviceAgingKind.BatteryWear, "Battery", "Battery wear is high enough to affect maintenance timing.", $"Wear estimate {Value(signals, "BatteryWearPercent"):0.#}%.", "Battery-only sessions may need lighter monitoring.", "Prefer plugged-in maintenance and battery preservation profile.", Score(Value(signals, "BatteryWearPercent"), 20, 55)));
        }

        if (Value(signals, "RamUsagePercent") >= 85)
        {
            aging.Add(Signal(AegisDeviceAgingKind.MemoryPressureGrowth, "Memory", "Memory pressure is above the long-term comfort range.", $"RAM pressure {Value(signals, "RamUsagePercent"):0.#}%.", "Recurring samples may show workload growth beyond device capacity.", "Prioritize startup and background app recommendations.", Score(Value(signals, "RamUsagePercent"), 80, 95)));
        }

        if (Value(signals, "DriverWarningCount") > 0)
        {
            aging.Add(Signal(AegisDeviceAgingKind.DriverInstability, "Drivers", "Driver warnings are present.", $"Driver warning count {Value(signals, "DriverWarningCount"):0}.", "Repeated driver warnings increase instability risk.", "Create a driver/runtime map before repair guidance.", 78));
        }

        if (aging.Count == 0)
        {
            aging.Add(Signal(AegisDeviceAgingKind.StartupSlowdown, "Long-term model", "No device aging risk is currently dominant.", "Current samples are within conservative thresholds.", "Continue trend collection over weeks.", "Keep passive modeling enabled.", 35));
        }

        await _store.WriteAsync(AgingFile, aging, cancellationToken);
        return aging;
    }

    private static AegisDeviceAgingSignal Signal(
        AegisDeviceAgingKind kind,
        string area,
        string trend,
        string evidence,
        string forecast,
        string action,
        int risk)
    {
        return new AegisDeviceAgingSignal(Guid.NewGuid().ToString("N"), kind, area, trend, evidence, forecast, action, risk);
    }

    private static int Score(double value, double warning, double critical)
    {
        if (value <= warning) return 45;
        if (value >= critical) return 95;
        return (int)Math.Clamp(45 + (value - warning) / Math.Max(1, critical - warning) * 50, 45, 95);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
