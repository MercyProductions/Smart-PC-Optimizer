using System.Diagnostics;
using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Devices;

public sealed class UnifiedDeviceModelService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public UnifiedDeviceModelService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string ModelFile => Path.Combine(_paths.DeviceModel, "unified-device-model.json");

    public async Task<AegisUnifiedDeviceModel> BuildAsync(
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisModuleRuntimeState> modules,
        IEnumerable<AegisRuntimeEnvironmentItem> runtimeItems,
        IEnumerable<AegisStorageIntelligenceFinding> storageFindings,
        IEnumerable<AegisHardwareDiagnosticFinding> hardwareFindings,
        IEnumerable<AegisTaskDefinition> scheduledTasks,
        IEnumerable<AegisSystemSnapshot> snapshots,
        IEnumerable<AegisSecureBoundary> boundaries,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var componentList = new List<AegisDeviceComponent>();
        componentList.AddRange(BuildHardwareComponents(hardwareFindings));
        componentList.AddRange(BuildDriverComponents(runtimeItems));
        componentList.Add(BuildServiceComponent(signals));
        componentList.AddRange(BuildProcessComponents());
        componentList.Add(BuildStartupComponent(signals));
        componentList.AddRange(BuildApplicationComponents(modules));
        componentList.Add(BuildScheduledTaskComponent(scheduledTasks));
        componentList.Add(BuildThermalComponent(signals));
        componentList.Add(BuildStorageComponent(signals, storageFindings));
        componentList.Add(BuildNetworkComponent(signals));
        componentList.Add(BuildSecurityComponent(signals));

        var activeConstraints = BuildConstraints(signals, componentList);
        var health = componentList.Count == 0 ? 100 : Math.Clamp((int)Math.Round(componentList.Average(component => component.HealthScore)), 0, 100);
        var model = new AegisUnifiedDeviceModel(
            "device.local",
            DateTimeOffset.Now,
            Environment.MachineName,
            Environment.OSVersion.VersionString,
            health,
            componentList.OrderBy(component => component.Kind).ThenBy(component => component.Name).ToList(),
            activeConstraints,
            boundaries.Select(boundary => $"{boundary.Kind}: {boundary.Validation}").ToList());

        await _store.WriteAsync(ModelFile, model, cancellationToken);
        return model;
    }

    public async Task<AegisUnifiedDeviceModel?> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<AegisUnifiedDeviceModel>(ModelFile, cancellationToken);
    }

    private static IEnumerable<AegisDeviceComponent> BuildHardwareComponents(IEnumerable<AegisHardwareDiagnosticFinding> findings)
    {
        var list = findings.ToList();
        if (list.Count == 0)
        {
            return [Component("hardware.local", AegisDeviceComponentKind.Hardware, "Local hardware", "Awaiting deeper inventory", "Windows", 82, [], Props("evidence", "No hardware warning signals were provided."))];
        }

        return list.Take(8).Select((finding, index) => Component(
            $"hardware.{index}",
            AegisDeviceComponentKind.Hardware,
            finding.Area,
            finding.Status,
            "Aegis.Diagnostics",
            Math.Clamp(100 - finding.SeverityScore, 0, 100),
            ["runtime", "device-health"],
            Props("evidence", finding.Evidence, "guidance", finding.Guidance)));
    }

    private static IEnumerable<AegisDeviceComponent> BuildDriverComponents(IEnumerable<AegisRuntimeEnvironmentItem> runtimeItems)
    {
        return runtimeItems
            .Where(item => item.Kind == AegisRuntimeKind.Driver || item.Id.Contains("driver", StringComparison.OrdinalIgnoreCase))
            .DefaultIfEmpty(new AegisRuntimeEnvironmentItem("runtime.drivers", AegisRuntimeKind.Driver, "Driver state", "Unknown", "Ready for mapping", "No driver warning signal.", "Use vendor diagnostics for precision."))
            .Take(5)
            .Select(item => Component(
                item.Id,
                AegisDeviceComponentKind.Driver,
                item.Name,
                item.Status,
                "Windows driver inventory",
                item.Status.Contains("warning", StringComparison.OrdinalIgnoreCase) ? 68 : 88,
                ["hardware", "stability"],
                Props("version", item.Version, "evidence", item.Evidence, "guidance", item.Guidance)));
    }

    private static AegisDeviceComponent BuildServiceComponent(IReadOnlyDictionary<string, double> signals)
    {
        var failures = Value(signals, "CriticalServiceCrashes") + Value(signals, "ServiceCorruptionSignals");
        return Component(
            "services.health",
            AegisDeviceComponentKind.Service,
            "Windows and third-party services",
            failures > 0 ? "Instability signals present" : "No instability signal",
            "Service Control Manager",
            failures > 0 ? 65 : 92,
            ["startup", "repair", "event-log"],
            Props("criticalServiceCrashes", failures.ToString("0"), "evidence", "Aggregated from local service and reliability signals."));
    }

    private static IEnumerable<AegisDeviceComponent> BuildProcessComponents()
    {
        try
        {
            return Process.GetProcesses()
                .OrderByDescending(SafeWorkingSet)
                .Take(10)
                .Select(process => Component(
                    $"process.{SafeName(process).ToLowerInvariant()}",
                    AegisDeviceComponentKind.Process,
                    SafeName(process),
                    "Running",
                    "Windows process table",
                    SafeWorkingSet(process) > 900L * 1024L * 1024L ? 70 : 88,
                    ["memory", "runtime"],
                    Props("workingSetBytes", SafeWorkingSet(process).ToString(), "pid", SafeId(process).ToString())));
        }
        catch
        {
            return [Component("process.capture", AegisDeviceComponentKind.Process, "Process inventory", "Unavailable", "Windows process table", 75, [], Props("evidence", "Process capture failed without changing system state."))];
        }
    }

    private static AegisDeviceComponent BuildStartupComponent(IReadOnlyDictionary<string, double> signals)
    {
        var count = Value(signals, "StartupAppCount");
        var slowdown = Value(signals, "StartupSlowdownSeconds");
        return Component(
            "startup.entries",
            AegisDeviceComponentKind.StartupEntry,
            "Startup entries",
            slowdown > 10 || count > 14 ? "Review suggested" : "Within expected range",
            "Startup registry, folders, and logon tasks",
            slowdown > 10 || count > 14 ? 72 : 90,
            ["boot", "scheduled-tasks", "applications"],
            Props("count", count.ToString("0"), "slowdownSeconds", slowdown.ToString("0.#")));
    }

    private static IEnumerable<AegisDeviceComponent> BuildApplicationComponents(IEnumerable<AegisModuleRuntimeState> modules)
    {
        return modules.Select(module => Component(
            $"module.{module.ModuleId}",
            AegisDeviceComponentKind.Application,
            module.ModuleId,
            module.Status,
            "Aegis module registry",
            module.HealthScore,
            ["launcher", "plugins", "runtime"],
            Props("version", module.Version, "state", module.State.ToString())));
    }

    private static AegisDeviceComponent BuildScheduledTaskComponent(IEnumerable<AegisTaskDefinition> scheduledTasks)
    {
        var tasks = scheduledTasks.ToList();
        var critical = tasks.Count(task => task.Priority == AegisTaskPriority.Critical);
        return Component(
            "scheduled-tasks.aegis",
            AegisDeviceComponentKind.ScheduledTask,
            "Aegis automation tasks",
            critical > 0 ? "Critical workflows available" : "Recommendation-first",
            "Aegis scheduler",
            90,
            ["automation", "maintenance", "rollback"],
            Props("count", tasks.Count.ToString(), "critical", critical.ToString()));
    }

    private static AegisDeviceComponent BuildThermalComponent(IReadOnlyDictionary<string, double> signals)
    {
        var cpu = Value(signals, "CpuTemperatureCelsius");
        var gpu = Value(signals, "GpuTemperatureCelsius");
        var max = Math.Max(cpu, gpu);
        return Component(
            "thermal.state",
            AegisDeviceComponentKind.ThermalState,
            "Thermal state",
            max >= 85 ? "Hot" : max >= 75 ? "Elevated" : "No thermal warning",
            "Local thermal probes",
            max >= 85 ? 58 : max >= 75 ? 72 : 90,
            ["hardware", "gaming", "battery"],
            Props("cpuCelsius", cpu.ToString("0.#"), "gpuCelsius", gpu.ToString("0.#")));
    }

    private static AegisDeviceComponent BuildStorageComponent(IReadOnlyDictionary<string, double> signals, IEnumerable<AegisStorageIntelligenceFinding> findings)
    {
        var free = Value(signals, "DiskFreePercent");
        var findingCount = findings.Count();
        return Component(
            "storage.state",
            AegisDeviceComponentKind.StorageState,
            "Storage state",
            free < 10 ? "Low free space" : findingCount > 0 ? "Optimization candidates" : "Healthy",
            "Storage intelligence",
            free < 10 ? 55 : free < 18 ? 70 : 90,
            ["cleanup", "startup", "reliability"],
            Props("freePercent", free.ToString("0.#"), "findings", findingCount.ToString()));
    }

    private static AegisDeviceComponent BuildNetworkComponent(IReadOnlyDictionary<string, double> signals)
    {
        var errors = Value(signals, "NetworkErrorCount") + Value(signals, "NetworkDropCount") + Value(signals, "DnsFailureCount");
        return Component(
            "network.state",
            AegisDeviceComponentKind.NetworkState,
            "Network state",
            errors > 0 ? "Reliability signals present" : "No network warning",
            "Network diagnostics",
            errors > 0 ? 72 : 90,
            ["updates", "cloud-optional", "diagnostics"],
            Props("networkSignals", errors.ToString("0")));
    }

    private static AegisDeviceComponent BuildSecurityComponent(IReadOnlyDictionary<string, double> signals)
    {
        var warnings = Value(signals, "DefenderDisabled") + Value(signals, "FirewallDisabled") + Value(signals, "SecurityCenterWarnings");
        return Component(
            "security.state",
            AegisDeviceComponentKind.SecurityState,
            "Security state",
            warnings > 0 ? "Attention required" : "No warning signal",
            "Windows Security Center",
            warnings > 0 ? 62 : 92,
            ["repair", "updates", "diagnostics"],
            Props("warningSignals", warnings.ToString("0")));
    }

    private static IReadOnlyList<string> BuildConstraints(IReadOnlyDictionary<string, double> signals, IEnumerable<AegisDeviceComponent> components)
    {
        var constraints = new List<string>();
        if (Value(signals, "DiskFreePercent") < 15) constraints.Add("Low storage is constraining maintenance timing.");
        if (Value(signals, "RamUsagePercent") > 82) constraints.Add("RAM pressure is high enough to delay background work.");
        if (Value(signals, "CpuTemperatureCelsius") >= 85 || Value(signals, "GpuTemperatureCelsius") >= 85) constraints.Add("Thermal load should reduce aggressive background scans.");
        if (components.Any(component => component.HealthScore < 65)) constraints.Add("One or more device components require guided review.");
        return constraints.Count == 0 ? ["No active platform constraints detected."] : constraints;
    }

    private static AegisDeviceComponent Component(string id, AegisDeviceComponentKind kind, string name, string status, string owner, int health, IReadOnlyList<string> relationships, IReadOnlyDictionary<string, string> properties)
    {
        return new AegisDeviceComponent(id, kind, name, status, owner, Math.Clamp(health, 0, 100), relationships, properties);
    }

    private static IReadOnlyDictionary<string, string> Props(params string[] values)
    {
        var props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i + 1 < values.Length; i += 2)
        {
            props[values[i]] = values[i + 1];
        }

        return props;
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }

    private static string SafeName(Process process)
    {
        try { return process.ProcessName; }
        catch { return "unknown"; }
    }

    private static int SafeId(Process process)
    {
        try { return process.Id; }
        catch { return 0; }
    }

    private static long SafeWorkingSet(Process process)
    {
        try { return process.WorkingSet64; }
        catch { return 0; }
    }
}
