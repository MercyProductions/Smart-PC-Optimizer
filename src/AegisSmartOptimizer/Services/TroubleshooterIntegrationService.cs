using System.IO;
using System.Text.Json;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class TroubleshooterIntegrationService
{
    private readonly ProcessRunner _runner;
    private readonly AppDataStore _store;

    public TroubleshooterIntegrationService(ProcessRunner runner, AppDataStore store)
    {
        _runner = runner;
        _store = store;
    }

    public async Task<SystemReadinessReport> BuildAndShareAsync(ScanReport report)
    {
        var launchBlockers = DetectLaunchBlockers(report);
        var missingRuntimes = await DetectMissingRuntimesAsync();
        var securityConflicts = await DetectSecurityConflictsAsync(report);
        var antiCheatRisks = await DetectAntiCheatRisksAsync();
        var score = CalculateReadinessScore(launchBlockers, missingRuntimes, securityConflicts, antiCheatRisks);

        var readiness = new SystemReadinessReport
        {
            Score = score,
            LaunchBlockers = launchBlockers,
            MissingRuntimes = missingRuntimes,
            SecurityConflicts = securityConflicts,
            AntiCheatAndGameRisks = antiCheatRisks,
            Summary = score switch
            {
                >= 90 => "System readiness is strong.",
                >= 70 => "System readiness is usable with a few cautions.",
                >= 50 => "System readiness needs attention before demanding apps or games.",
                _ => "System readiness is degraded. Resolve blockers before launching sensitive workloads."
            }
        };

        foreach (var path in await WriteHandoffAsync(report, readiness))
        {
            readiness.TroubleshooterHandoffPaths.Add(path);
        }

        await _store.SaveActionLogAsync("system-readiness", readiness);
        return readiness;
    }

    private static List<string> DetectLaunchBlockers(ScanReport report)
    {
        var blockers = new List<string>();
        if (report.Snapshot.SystemDriveFreeBytes is > 0 and < 10L * 1024 * 1024 * 1024)
        {
            blockers.Add("System drive free space is critically low.");
        }

        if (report.Snapshot.FailedServiceCount > 3)
        {
            blockers.Add($"{report.Snapshot.FailedServiceCount} failed or stopped auto-start service(s) may block apps.");
        }

        if (report.Snapshot.CriticalEventCount > 0)
        {
            blockers.Add($"{report.Snapshot.CriticalEventCount} critical System event(s) were found recently.");
        }

        return blockers;
    }

    private async Task<List<string>> DetectMissingRuntimesAsync()
    {
        var missing = new List<string>();
        var dotnet = await _runner.RunAsync("dotnet.exe", "--list-runtimes", 30000);
        if (!dotnet.Output.Contains("Microsoft.WindowsDesktop.App 8.", StringComparison.OrdinalIgnoreCase))
        {
            missing.Add(".NET 8 Windows Desktop runtime was not detected by dotnet --list-runtimes.");
        }

        var vc = await _runner.RunPowerShellAsync("""
            $keys = 'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64','HKLM:\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x64'
            $ok = $false
            foreach ($key in $keys) { if (Test-Path $key) { $ok = $true } }
            if ($ok) { 'VC++ runtime detected' } else { 'VC++ runtime missing' }
            """, 30000);
        if (vc.Output.Contains("missing", StringComparison.OrdinalIgnoreCase))
        {
            missing.Add("Microsoft Visual C++ 2015-2022 runtime was not found in common registry locations.");
        }

        return missing;
    }

    private async Task<List<string>> DetectSecurityConflictsAsync(ScanReport report)
    {
        var conflicts = new List<string>();
        if (!report.Snapshot.SecurityStatus.Contains("Running", StringComparison.OrdinalIgnoreCase))
        {
            conflicts.Add($"Security baseline is not fully healthy: {report.Snapshot.SecurityStatus}");
        }

        var av = await _runner.RunPowerShellAsync("""
            Get-CimInstance -Namespace root/SecurityCenter2 -ClassName AntivirusProduct -ErrorAction SilentlyContinue |
              Select-Object -ExpandProperty displayName
            """, 30000);
        var products = av.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (products.Count > 1)
        {
            conflicts.Add($"Multiple antivirus products detected: {string.Join(", ", products)}.");
        }

        return conflicts;
    }

    private async Task<List<string>> DetectAntiCheatRisksAsync()
    {
        var risks = new List<string>();
        var services = await _runner.RunPowerShellAsync("""
            Get-Service -ErrorAction SilentlyContinue |
              Where-Object { $_.Name -match 'EasyAntiCheat|BEService|vgc|FACEIT|EAAntiCheat|PnkBstr' -or $_.DisplayName -match 'Easy Anti-Cheat|BattlEye|Vanguard|FACEIT|EA AntiCheat|PunkBuster' } |
              Select-Object Name,DisplayName,Status | ConvertTo-Json -Depth 2
            """, 30000);
        if (!string.IsNullOrWhiteSpace(services.Output) && !services.Output.Trim().Equals("null", StringComparison.OrdinalIgnoreCase))
        {
            risks.Add("Game anti-cheat services are installed. Some repair actions, overlays, or debuggers can conflict with protected games.");
        }

        var virtualization = await _runner.RunPowerShellAsync("(Get-CimInstance Win32_ComputerSystem).HypervisorPresent", 30000);
        if (virtualization.Output.Contains("True", StringComparison.OrdinalIgnoreCase))
        {
            risks.Add("Hypervisor is present. A few older anti-cheat systems may object to virtualization-based features.");
        }

        return risks;
    }

    private async Task<IReadOnlyList<string>> WriteHandoffAsync(ScanReport report, SystemReadinessReport readiness)
    {
        var paths = new List<string>();
        var desktopAegis = FindAegisRoot();
        var localPath = Path.Combine(_store.BasePath, "TroubleshooterHandoff", "smart-optimizer-readiness.json");
        paths.Add(await WriteAsync(localPath, report, readiness));

        if (!string.IsNullOrWhiteSpace(desktopAegis))
        {
            paths.Add(await WriteAsync(Path.Combine(desktopAegis, "Runtime Data", "Smart PC Optimizer", "troubleshooter-handoff.json"), report, readiness));
            paths.Add(await WriteAsync(Path.Combine(desktopAegis, "Runtime Data", "Aegis Automatic Troubleshooter", "smart-pc-optimizer-latest.json"), report, readiness));
        }

        return paths;
    }

    private static async Task<string> WriteAsync(string path, ScanReport report, SystemReadinessReport readiness)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(new
        {
            CreatedAt = DateTimeOffset.Now,
            Source = "Aegis Smart PC Optimizer",
            Readiness = readiness,
            ScanSummary = new
            {
                report.Snapshot.HealthScore,
                report.Snapshot.SystemDriveFreeBytes,
                report.Snapshot.StartupAppCount,
                report.Snapshot.FailedServiceCount,
                report.Snapshot.CriticalEventCount,
                report.Snapshot.WindowsUpdateStatus,
                report.Snapshot.SecurityStatus
            },
            Recommendations = report.Recommendations.Select(r => new
            {
                r.Severity,
                r.Category,
                r.Problem,
                r.SuggestedFix,
                r.RiskLevel,
                r.ImpactScore
            })
        }, new JsonSerializerOptions { WriteIndented = true }));
        return path;
    }

    private static int CalculateReadinessScore(params List<string>[] buckets)
    {
        var penalty = buckets.Sum(bucket => bucket.Count) * 8;
        return Math.Clamp(100 - penalty, 0, 100);
    }

    private static string? FindAegisRoot()
    {
        var current = AppContext.BaseDirectory;
        while (!string.IsNullOrWhiteSpace(current))
        {
            if (Path.GetFileName(current).Equals("Aegis", StringComparison.OrdinalIgnoreCase))
            {
                return current.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }

            current = Directory.GetParent(current)?.FullName;
        }

        var desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Aegis");
        return Directory.Exists(desktop) ? desktop : null;
    }
}
