using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Optimization;

public sealed class DynamicOptimizationLayer
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public DynamicOptimizationLayer(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string PlansFile => Path.Combine(_paths.Intelligence, "dynamic-optimization-plans.json");

    public async Task<IReadOnlyList<AegisDynamicOptimizationPlan>> BuildAsync(
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisWorkloadSignal> workloads,
        IEnumerable<AegisBehaviorInsight> behavior,
        IEnumerable<AegisDeviceAgingSignal> aging,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var plans = new List<AegisDynamicOptimizationPlan>();
        var hardwareContext = HardwareContext(signals);
        var usageContext = UsageContext(workloads, behavior);

        if (Value(signals, "DiskFreePercent") < 15)
        {
            plans.Add(Plan(
                AegisOptimizationAdaptationKind.StoragePressure,
                "Storage cleanup strategy",
                hardwareContext,
                usageContext,
                "Prioritize report-first cleanup categories and cache growth analysis before any deletion.",
                "Never auto-delete user files or unknown folders.",
                88,
                true));
        }

        if (Math.Max(Value(signals, "CpuTemperatureCelsius"), Value(signals, "GpuTemperatureCelsius")) >= 80)
        {
            plans.Add(Plan(
                AegisOptimizationAdaptationKind.ThermalCondition,
                "Thermal-aware maintenance",
                hardwareContext,
                usageContext,
                "Reduce polling frequency, avoid benchmarks, and recommend thermal diagnostics.",
                "Monitoring changes only; no fan or firmware control.",
                86,
                false));
        }

        if (workloads.Any(item => item.Kind == AegisWorkloadKind.Gaming))
        {
            plans.Add(Plan(
                AegisOptimizationAdaptationKind.WorkloadProfile,
                "Gaming-safe optimization",
                hardwareContext,
                usageContext,
                "Pause non-critical scans and raise overlay conflict recommendations.",
                "Reversible profile guidance only.",
                90,
                false));
        }

        if (hardwareContext.Contains("low-resource", StringComparison.OrdinalIgnoreCase))
        {
            plans.Add(Plan(
                AegisOptimizationAdaptationKind.HardwareClass,
                "Low-resource device policy",
                hardwareContext,
                usageContext,
                "Prefer fewer background samples, smaller histories, and recommendation batching.",
                "No automatic service or startup changes.",
                82,
                false));
        }

        foreach (var agingSignal in aging.Where(item => item.RiskScore >= 70))
        {
            plans.Add(Plan(
                AegisOptimizationAdaptationKind.UsageHistory,
                agingSignal.Area,
                hardwareContext,
                usageContext,
                agingSignal.PreventativeAction,
                "Predictive guidance only until the user approves a workflow.",
                agingSignal.RiskScore,
                true));
        }

        if (plans.Count == 0)
        {
            plans.Add(Plan(
                AegisOptimizationAdaptationKind.UsageHistory,
                "Balanced adaptive policy",
                hardwareContext,
                usageContext,
                "Maintain passive monitoring and rank recommendations by impact.",
                "No automatic optimization is needed.",
                62,
                false));
        }

        await _store.WriteAsync(PlansFile, plans, cancellationToken);
        return plans;
    }

    private static string HardwareContext(IReadOnlyDictionary<string, double> signals)
    {
        if (Value(signals, "RamUsagePercent") > 80 && Value(signals, "BackgroundProcessCount") > 130)
        {
            return "low-resource or memory-constrained device";
        }

        if (Value(signals, "CpuTemperatureCelsius") > 0 || Value(signals, "GpuTemperatureCelsius") > 0)
        {
            return "thermal-aware workstation";
        }

        return "general Windows 10/11 device";
    }

    private static string UsageContext(IEnumerable<AegisWorkloadSignal> workloads, IEnumerable<AegisBehaviorInsight> behavior)
    {
        var active = workloads.Where(item => item.IsActive).Select(item => item.Kind.ToString()).Distinct().ToList();
        var insights = behavior.Select(item => item.Title).Take(2).ToList();
        return string.Join("; ", active.Concat(insights).DefaultIfEmpty("no strong usage pattern yet"));
    }

    private static AegisDynamicOptimizationPlan Plan(
        AegisOptimizationAdaptationKind kind,
        string target,
        string hardware,
        string usage,
        string adjustment,
        string boundary,
        int impact,
        bool confirmation)
    {
        return new AegisDynamicOptimizationPlan(Guid.NewGuid().ToString("N"), kind, target, hardware, usage, adjustment, boundary, impact, confirmation);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
