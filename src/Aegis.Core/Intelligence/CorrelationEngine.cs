using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Intelligence;

public sealed class CorrelationEngine
{
    public IReadOnlyList<AegisRootCauseChain> Analyze(IEnumerable<AegisTelemetryRecord> telemetry, IEnumerable<AegisModuleRuntimeState> moduleStates)
    {
        var latest = telemetry
            .GroupBy(record => record.Metric, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(record => record.CreatedAt).First().Value, StringComparer.OrdinalIgnoreCase);

        var chains = new List<AegisRootCauseChain>();

        AddStartupDiskChain(chains, latest);
        AddBrowserMemoryChain(chains, latest);
        AddGpuCrashChain(chains, latest);
        AddUpdateServiceChain(chains, latest);
        AddDriverBsodChain(chains, latest);
        AddGamingStutterChain(chains, latest);
        AddModuleStateChains(chains, moduleStates);

        return chains
            .OrderByDescending(chain => chain.ImpactScore)
            .ThenBy(chain => chain.Title)
            .ToList();
    }

    private static void AddStartupDiskChain(List<AegisRootCauseChain> chains, IReadOnlyDictionary<string, double> latest)
    {
        var startupSlowdown = Value(latest, "StartupSlowdownSeconds");
        var diskUsage = Value(latest, "DiskUsagePercent");
        var startupItems = Value(latest, "StartupAppCount");

        if (startupSlowdown < 8 || diskUsage < 80)
        {
            return;
        }

        chains.Add(new AegisRootCauseChain(
            "chain.startup-disk-pressure",
            "Startup slowdown tied to disk pressure",
            "Boot delay and high disk activity appear together, which points to startup load rather than a generic cleanup issue.",
            startupItems >= 16 ? "Too many startup entries are competing for disk access during sign-in." : "Disk activity is saturated during the startup window.",
            $"Startup slowdown: {startupSlowdown:0.#}s, disk usage: {diskUsage:0.#}%, startup apps: {startupItems:0}",
            "Open the Startup Audit workflow, group launchers/updaters, and delay or disable only confirmed nonessential items.",
            Impact(startupSlowdown, 8, 28),
            diskUsage >= 90 ? "High" : "Medium",
            true,
            true,
            ["node.startup.apps", "node.disk.system", "node.task.logon"]));
    }

    private static void AddBrowserMemoryChain(List<AegisRootCauseChain> chains, IReadOnlyDictionary<string, double> latest)
    {
        var ram = Value(latest, "RamUsagePercent");
        var browserProcesses = Value(latest, "BrowserProcessCount");
        var browserRamBytes = Value(latest, "BrowserRamBytes");
        var browserRamGb = browserRamBytes / 1024d / 1024d / 1024d;

        if (ram < 78 || (browserProcesses < 6 && browserRamGb < 2))
        {
            return;
        }

        chains.Add(new AegisRootCauseChain(
            "chain.browser-ram-pressure",
            "RAM pressure tied to browser workload",
            "Memory pressure lines up with heavy browser process count, so closing random background services is unlikely to help.",
            "Browser tabs, extensions, or web apps are the strongest local contributor to idle RAM pressure.",
            $"RAM usage: {ram:0.#}%, browser processes: {browserProcesses:0}, browser memory: {browserRamGb:0.0} GB",
            "Review browser startup behavior, sleeping tabs, extensions, and high-memory tabs before changing system services.",
            Impact(ram, 78, 24),
            browserRamGb >= 4 ? "High" : "Medium",
            false,
            true,
            ["node.process.browser", "node.memory.system", "node.installed.browser"]));
    }

    private static void AddGpuCrashChain(List<AegisRootCauseChain> chains, IReadOnlyDictionary<string, double> latest)
    {
        var gpuTemperature = Value(latest, "GpuTemperatureCelsius");
        var gameCrashes = Value(latest, "GameCrashCount");

        if (gpuTemperature < 85 || gameCrashes < 1)
        {
            return;
        }

        chains.Add(new AegisRootCauseChain(
            "chain.gpu-thermal-game-crashes",
            "Game crashes tied to GPU thermal pressure",
            "Game crash events appear alongside high GPU temperature, which suggests stability testing before software cleanup.",
            "Thermal pressure or throttling may be destabilizing games or graphics drivers.",
            $"GPU temperature: {gpuTemperature:0.#} C, recent game crashes: {gameCrashes:0}",
            "Use Gaming Stability profile, check fans/airflow, reduce overlays, and review GPU driver crash events.",
            Impact(gpuTemperature, 85, 30),
            gpuTemperature >= 92 ? "High" : "Medium",
            false,
            true,
            ["node.hardware.gpu", "node.driver.display", "node.event.game-crash"]));
    }

    private static void AddUpdateServiceChain(List<AegisRootCauseChain> chains, IReadOnlyDictionary<string, double> latest)
    {
        var failedUpdates = Value(latest, "FailedUpdateCount");
        var serviceCorruption = Value(latest, "ServiceCorruptionSignals");
        var serviceCrashes = Value(latest, "CriticalServiceCrashes");

        if (failedUpdates < 1 || (serviceCorruption < 1 && serviceCrashes < 1))
        {
            return;
        }

        chains.Add(new AegisRootCauseChain(
            "chain.update-service-corruption",
            "Failed updates tied to service health",
            "Update failures and service corruption indicators are connected, so the right path is Windows Update repair validation.",
            "Windows Update dependencies may be stopped, corrupted, or repeatedly failing.",
            $"Failed updates: {failedUpdates:0}, service corruption signals: {serviceCorruption:0}, service crashes: {serviceCrashes:0}",
            "Run the guided Windows Update repair workflow with service checks, cache validation, SFC, and DISM shortcuts.",
            Impact(failedUpdates + serviceCorruption + serviceCrashes, 2, 32),
            serviceCrashes >= 3 ? "High" : "Medium",
            true,
            true,
            ["node.service.wuauserv", "node.service.bits", "node.event.windows-update"]));
    }

    private static void AddDriverBsodChain(List<AegisRootCauseChain> chains, IReadOnlyDictionary<string, double> latest)
    {
        var driverWarnings = Value(latest, "DriverWarningCount");
        var bsodCount = Value(latest, "BsodCount");

        if (driverWarnings < 1 || bsodCount < 1)
        {
            return;
        }

        chains.Add(new AegisRootCauseChain(
            "chain.driver-bsod-instability",
            "Driver warnings tied to BSOD history",
            "Driver warnings and blue-screen indicators appear together, which is a stability risk that should not be treated as cleanup.",
            "A driver or kernel-adjacent component may be failing under load.",
            $"Driver warnings: {driverWarnings:0}, BSOD indicators: {bsodCount:0}",
            "Open Driver Intelligence, review crash-prone drivers, and use vendor diagnostics. Do not auto-download replacement drivers.",
            Impact(driverWarnings + bsodCount, 2, 34),
            bsodCount >= 2 ? "High" : "Medium",
            false,
            false,
            ["node.driver.display", "node.event.bsod", "node.hardware.system"]));
    }

    private static void AddGamingStutterChain(List<AegisRootCauseChain> chains, IReadOnlyDictionary<string, double> latest)
    {
        var backgroundProcesses = Value(latest, "BackgroundProcessCount");
        var stutterEvents = Value(latest, "GamingStutterEvents");
        var overlays = Value(latest, "OverlayConflictCount");

        if (backgroundProcesses < 65 || (stutterEvents < 1 && overlays < 2))
        {
            return;
        }

        chains.Add(new AegisRootCauseChain(
            "chain.background-apps-gaming-stutter",
            "Gaming stutter tied to background app load",
            "Background process count and gaming symptoms appear together, suggesting targeted clean launch review.",
            "Launchers, overlays, updaters, and sync apps may be competing with games.",
            $"Background processes: {backgroundProcesses:0}, stutter events: {stutterEvents:0}, overlay conflicts: {overlays:0}",
            "Use Clean Launch preview to suppress only approved noncritical apps and restore everything after the session.",
            Impact(backgroundProcesses, 65, 26),
            overlays >= 3 ? "High" : "Medium",
            true,
            true,
            ["node.process.background", "node.installed.game-launchers", "node.profile.gaming"]));
    }

    private static void AddModuleStateChains(List<AegisRootCauseChain> chains, IEnumerable<AegisModuleRuntimeState> moduleStates)
    {
        foreach (var state in moduleStates.Where(state => state.State is AegisModuleState.Error or AegisModuleState.NeedsUpdate))
        {
            chains.Add(new AegisRootCauseChain(
                $"chain.module.{state.ModuleId}",
                $"Module state issue: {state.ModuleId}",
                "A platform module is reporting an unhealthy state.",
                state.State == AegisModuleState.NeedsUpdate ? "Module version drift can cause stale diagnostics." : "Module runtime error requires attention.",
                $"{state.ModuleId}: {state.Status}",
                "Open the launcher module details and repair or update the affected module before running deeper automation.",
                12,
                "Medium",
                true,
                true,
                [$"node.module.{state.ModuleId}"]));
        }
    }

    private static double Value(IReadOnlyDictionary<string, double> latest, string metric)
    {
        return latest.TryGetValue(metric, out var value) ? value : 0;
    }

    private static int Impact(double value, double threshold, int max)
    {
        if (threshold <= 0)
        {
            return max;
        }

        var ratio = Math.Clamp(value / threshold, 1, 2);
        return Math.Clamp((int)Math.Round(max * ratio / 2), 10, max);
    }
}
