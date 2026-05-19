using System.Diagnostics;
using System.IO;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Services;

public sealed class ProcessService
{
    private static readonly HashSet<string> CriticalProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "System",
        "Registry",
        "Idle",
        "smss",
        "csrss",
        "wininit",
        "winlogon",
        "services",
        "lsass",
        "svchost",
        "dwm"
    };

    private readonly LoggingService _logger;

    public ProcessService(LoggingService logger)
    {
        _logger = logger;
    }

    public async Task<List<ProcessItem>> GetHighResourceProcessesAsync(IEnumerable<string> ignoredProcesses)
    {
        var ignored = new HashSet<string>(ignoredProcesses, StringComparer.OrdinalIgnoreCase);
        var first = SnapshotProcesses();
        var started = DateTimeOffset.Now;
        await Task.Delay(650);
        var elapsed = Math.Max(1, (DateTimeOffset.Now - started).TotalMilliseconds);

        var items = new List<ProcessItem>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                var name = process.ProcessName;
                if (ignored.Contains(name))
                {
                    continue;
                }

                first.TryGetValue(process.Id, out var previousCpu);
                var cpuDelta = (process.TotalProcessorTime - previousCpu).TotalMilliseconds;
                var cpuPercent = Math.Clamp(cpuDelta / elapsed / Environment.ProcessorCount * 100, 0, 100);
                var path = GetProcessPath(process);
                var isCritical = IsSystemCritical(process, path);
                var memory = process.WorkingSet64;

                if (cpuPercent < 1 && memory < 150 * 1024 * 1024 && !isCritical)
                {
                    continue;
                }

                items.Add(new ProcessItem
                {
                    ProcessId = process.Id,
                    Name = name,
                    Path = path,
                    Publisher = GetPublisher(path),
                    CpuPercent = Math.Round(cpuPercent, 1),
                    MemoryBytes = memory,
                    IsSystemCritical = isCritical,
                    RiskLevel = isCritical ? RiskLevel.High : RiskLevel.Medium,
                    Recommendation = isCritical
                        ? "System-critical. Aegis will not recommend ending this process."
                        : cpuPercent > 15
                            ? "High CPU usage. Review before ending."
                            : "High memory footprint. End only if you recognize it and saved work."
                });
            }
            catch
            {
                // Process exited or denied access during scan.
            }
            finally
            {
                process.Dispose();
            }
        }

        return items
            .OrderByDescending(p => p.CpuPercent)
            .ThenByDescending(p => p.MemoryBytes)
            .Take(80)
            .ToList();
    }

    public async Task<string> EndProcessAsync(ProcessItem item, bool dryRun = false)
    {
        if (item.IsSystemCritical)
        {
            return "Aegis blocked this action because the process is system-critical.";
        }

        if (dryRun)
        {
            return $"Dry run: would request ending {item.Name} ({item.ProcessId}). No process was ended.";
        }

        try
        {
            using var process = Process.GetProcessById(item.ProcessId);
            process.Kill(entireProcessTree: false);
            await _logger.InfoAsync($"Ended process {item.Name} ({item.ProcessId}).");
            return $"Ended {item.Name}.";
        }
        catch (Exception ex)
        {
            await _logger.WarnAsync($"Could not end process {item.Name} ({item.ProcessId}): {ex.Message}");
            return $"Could not end {item.Name}: {ex.Message}";
        }
    }

    private static Dictionary<int, TimeSpan> SnapshotProcesses()
    {
        var snapshot = new Dictionary<int, TimeSpan>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                snapshot[process.Id] = process.TotalProcessorTime;
            }
            catch
            {
                // Ignore processes that deny access.
            }
            finally
            {
                process.Dispose();
            }
        }

        return snapshot;
    }

    private static bool IsSystemCritical(Process process, string path)
    {
        if (CriticalProcessNames.Contains(process.ProcessName))
        {
            return true;
        }

        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        return !string.IsNullOrWhiteSpace(path)
               && path.StartsWith(Path.Combine(windows, "System32"), StringComparison.OrdinalIgnoreCase);
    }

    private static string GetProcessPath(Process process)
    {
        try
        {
            return process.MainModule?.FileName ?? "Unavailable";
        }
        catch
        {
            return "Unavailable";
        }
    }

    private static string GetPublisher(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                return Formatters.SafeText(FileVersionInfo.GetVersionInfo(path).CompanyName);
            }
        }
        catch
        {
            // Metadata is optional.
        }

        return "Unknown";
    }
}
