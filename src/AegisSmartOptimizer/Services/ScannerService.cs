using System.IO;
using System.Text.Json;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class ScannerService
{
    private readonly CleanupService _cleanupService;
    private readonly StartupService _startupService;
    private readonly ProcessService _processService;
    private readonly ServicesAnalyzer _servicesAnalyzer;
    private readonly RecommendationEngine _recommendationEngine;
    private readonly ProcessRunner _runner;
    private readonly AppDataStore _store;
    private readonly LoggingService _logger;
    private readonly ScanReportExportService _reportExportService;
    private readonly SafetyPolicyService _safetyPolicy;

    public ScannerService(
        CleanupService cleanupService,
        StartupService startupService,
        ProcessService processService,
        ServicesAnalyzer servicesAnalyzer,
        RecommendationEngine recommendationEngine,
        ProcessRunner runner,
        AppDataStore store,
        LoggingService logger,
        ScanReportExportService reportExportService,
        SafetyPolicyService safetyPolicy)
    {
        _cleanupService = cleanupService;
        _startupService = startupService;
        _processService = processService;
        _servicesAnalyzer = servicesAnalyzer;
        _recommendationEngine = recommendationEngine;
        _runner = runner;
        _store = store;
        _logger = logger;
        _reportExportService = reportExportService;
        _safetyPolicy = safetyPolicy;
    }

    public async Task<ScanReport> ScanAsync()
    {
        await _logger.InfoAsync("Smart scan started.");
        var settings = await _store.LoadSettingsAsync();

        var cleanupTask = _cleanupService.ScanAsync(includeBrowserCaches: true);
        var startupTask = _startupService.GetStartupItemsAsync();
        var processTask = _processService.GetHighResourceProcessesAsync(settings.IgnoredProcesses);
        var servicesTask = _servicesAnalyzer.AnalyzeAsync();
        var updateTask = GetWindowsUpdateStatusAsync();
        var securityTask = GetSecurityStatusAsync();
        var bootTask = GetBootTimeEstimateAsync();
        var criticalEventsTask = GetCriticalEventCountAsync();

        await Task.WhenAll(cleanupTask, startupTask, processTask, servicesTask, updateTask, securityTask, bootTask, criticalEventsTask);

        var drive = GetSystemDrive();
        var cleanupTargets = cleanupTask.Result;
        var startupItems = startupTask.Result;
        var processItems = processTask.Result;
        var serviceItems = servicesTask.Result;
        var updateStatus = updateTask.Result;
        var securityStatus = securityTask.Result;
        var criticalEventCount = criticalEventsTask.Result;
        var recommendations = _recommendationEngine.BuildRecommendations(
            cleanupTargets,
            startupItems,
            processItems,
            serviceItems,
            updateStatus,
            securityStatus,
            drive?.AvailableFreeSpace ?? 0);

        var score = _recommendationEngine.CalculateHealthScore(recommendations);
        var diskUsage = drive is null || !drive.IsReady ? 0 : 100 - ((double)drive.AvailableFreeSpace / drive.TotalSize * 100);

        var snapshot = new HealthSnapshot
        {
            HealthScore = score,
            CpuUsagePercent = processItems.Count == 0 ? 0 : Math.Min(100, processItems.Sum(p => p.CpuPercent)),
            MemoryUsagePercent = await GetMemoryUsagePercentAsync(),
            DiskUsagePercent = Math.Round(diskUsage, 1),
            BootHealth = startupItems.Count(i => i.EstimatedImpact == "High") > 2 ? "Heavy" : "Good",
            StorageStatus = _recommendationEngine.GetStorageStatus(drive),
            StartupImpact = startupItems.Count(i => i.EstimatedImpact is "High" or "Medium") switch
            {
                >= 8 => "High",
                >= 4 => "Moderate",
                _ => "Low"
            },
            BackgroundProcessLoad = processItems.Count(p => p.CpuPercent > 5) switch
            {
                >= 8 => "High",
                >= 4 => "Moderate",
                _ => "Normal"
            },
            WindowsUpdateStatus = updateStatus,
            SecurityStatus = securityStatus,
            LastScanTime = DateTimeOffset.Now,
            EstimatedRecoverableBytes = cleanupTargets.Sum(t => t.EstimatedBytes),
            BootTimeEstimate = bootTask.Result,
            IdleMemoryBytes = await GetIdleMemoryBytesAsync(),
            StartupAppCount = startupItems.Count,
            SystemDriveFreeBytes = drive?.AvailableFreeSpace ?? 0,
            BackgroundProcessCount = processItems.Count,
            FailedServiceCount = serviceItems.Count(s => s.IsFailedOrStoppedAutoStart),
            CriticalEventCount = criticalEventCount
        };

        var warnings = BuildScanWarnings(cleanupTargets, securityStatus, updateStatus, criticalEventCount);

        var report = new ScanReport
        {
            CreatedAt = DateTimeOffset.Now,
            Snapshot = snapshot,
            Recommendations = recommendations,
            CleanupTargets = cleanupTargets,
            StartupItems = startupItems,
            ProcessItems = processItems,
            ServiceItems = serviceItems,
            SkippedItems = cleanupTargets
                .Where(t => !_safetyPolicy.ValidateCleanupTarget(t).IsAllowed)
                .Select(t => $"{t.Category}: {_safetyPolicy.ValidateCleanupTarget(t).Reason}")
                .ToList(),
            Warnings = warnings
        };

        report.ReportJsonPath = await _reportExportService.ExportJsonAsync(report);
        report.ReportTextPath = await _reportExportService.ExportTextAsync(report);

        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = "Smart scan",
            Category = "Scanner",
            Details = $"{recommendations.Count} recommendation(s), {cleanupTargets.Sum(t => t.EstimatedBytes) / 1024 / 1024} MB recoverable.",
            HasRollback = false
        });
        await _store.SaveActionLogAsync("scan-report", report);
        await _logger.InfoAsync("Smart scan completed.");
        return report;
    }

    public async Task<List<Recommendation>> GetExtraWindowsHealthChecksAsync()
    {
        var recommendations = new List<Recommendation>();
        var trimStatus = await _runner.RunAsync("cmd.exe", "/c fsutil behavior query DisableDeleteNotify", 30000);
        if (trimStatus.Output.Contains("= 1", StringComparison.OrdinalIgnoreCase))
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Warning,
                Category = "Storage",
                Problem = "TRIM appears disabled for SSDs.",
                WhyItMatters = "TRIM helps SSDs maintain write performance over time.",
                SuggestedFix = "Run fsutil behavior set DisableDeleteNotify 0 from an elevated terminal after verifying SSD usage.",
                RiskLevel = RiskLevel.Medium,
                Reversible = true,
                ConfirmationRequired = true
            });
        }

        var events = await _runner.RunPowerShellAsync("Get-WinEvent -FilterHashtable @{LogName='System'; Level=1; StartTime=(Get-Date).AddDays(-7)} -MaxEvents 3 -ErrorAction SilentlyContinue | Select-Object ProviderName,Id,TimeCreated,Message | ConvertTo-Json -Depth 3", 60000);
        if (!string.IsNullOrWhiteSpace(events.Output) && !events.Output.Trim().Equals("null", StringComparison.OrdinalIgnoreCase))
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Warning,
                Category = "Event Viewer",
                Problem = "Recent critical system events were found.",
                WhyItMatters = "Critical events can point to driver, disk, power, or update failures.",
                SuggestedFix = "Review Event Viewer details before making optimization changes.",
                RiskLevel = RiskLevel.Low,
                Reversible = true,
                ConfirmationRequired = false
            });
        }

        return recommendations;
    }

    private async Task<string> GetWindowsUpdateStatusAsync()
    {
        const string script = """
            $hotfix = Get-HotFix | Sort-Object InstalledOn -Descending | Select-Object -First 1
            if ($null -eq $hotfix) { "Not checked" }
            else {
              $age = (New-TimeSpan -Start $hotfix.InstalledOn -End (Get-Date)).Days
              if ($age -gt 45) { "Last quality update looks old: $($hotfix.HotFixID) installed $($hotfix.InstalledOn.ToShortDateString())" }
              else { "Recent update: $($hotfix.HotFixID) installed $($hotfix.InstalledOn.ToShortDateString())" }
            }
            """;

        var result = await _runner.RunPowerShellAsync(script, 60000);
        return string.IsNullOrWhiteSpace(result.Output) ? "Not checked" : result.Output.Trim();
    }

    private async Task<string> GetSecurityStatusAsync()
    {
        const string script = """
            $defender = Get-Service WinDefend -ErrorAction SilentlyContinue
            $firewall = Get-Service MpsSvc -ErrorAction SilentlyContinue
            "Defender: $($defender.Status); Firewall: $($firewall.Status)"
            """;

        var result = await _runner.RunPowerShellAsync(script, 60000);
        return string.IsNullOrWhiteSpace(result.Output) ? "Not checked" : result.Output.Trim();
    }

    private async Task<double> GetMemoryUsagePercentAsync()
    {
        const string script = """
            $os = Get-CimInstance Win32_OperatingSystem
            $used = ($os.TotalVisibleMemorySize - $os.FreePhysicalMemory) / $os.TotalVisibleMemorySize * 100
            [math]::Round($used, 1)
            """;

        var result = await _runner.RunPowerShellAsync(script, 30000);
        return double.TryParse(result.Output.Trim(), out var value) ? value : 0;
    }

    private async Task<long> GetIdleMemoryBytesAsync()
    {
        const string script = """
            $os = Get-CimInstance Win32_OperatingSystem
            [int64](($os.TotalVisibleMemorySize - $os.FreePhysicalMemory) * 1024)
            """;

        var result = await _runner.RunPowerShellAsync(script, 30000);
        return long.TryParse(result.Output.Trim(), out var value) ? value : 0;
    }

    private async Task<string> GetBootTimeEstimateAsync()
    {
        const string script = """
            $events = Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-Diagnostics-Performance/Operational'; Id=100} -MaxEvents 1 -ErrorAction SilentlyContinue
            if ($events -and $events.Properties.Count -gt 6) {
              $ms = [int]$events.Properties[6].Value
              "$([math]::Round($ms / 1000, 1)) seconds"
            } else {
              "Unavailable"
            }
            """;

        var result = await _runner.RunPowerShellAsync(script, 60000);
        return string.IsNullOrWhiteSpace(result.Output) ? "Unavailable" : result.Output.Trim();
    }

    private async Task<int> GetCriticalEventCountAsync()
    {
        const string script = """
            $events = Get-WinEvent -FilterHashtable @{LogName='System'; Level=1; StartTime=(Get-Date).AddDays(-7)} -ErrorAction SilentlyContinue
            @($events).Count
            """;

        var result = await _runner.RunPowerShellAsync(script, 60000);
        return int.TryParse(result.Output.Trim(), out var count) ? count : 0;
    }

    private List<string> BuildScanWarnings(IEnumerable<CleanupTarget> cleanupTargets, string securityStatus, string updateStatus, int criticalEventCount)
    {
        var warnings = new List<string>();
        foreach (var target in cleanupTargets)
        {
            var decision = _safetyPolicy.ValidateCleanupTarget(target);
            if (!decision.IsAllowed)
            {
                warnings.Add($"{target.Category} skipped by safety policy: {decision.Reason}");
            }
        }

        if (!securityStatus.Contains("Running", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add($"Security service status needs review: {securityStatus}");
        }

        if (updateStatus.Contains("old", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add(updateStatus);
        }

        if (criticalEventCount > 0)
        {
            warnings.Add($"{criticalEventCount} critical System event(s) found in the last 7 days.");
        }

        return warnings;
    }

    private static DriveInfo? GetSystemDrive()
    {
        var root = Path.GetPathRoot(Environment.SystemDirectory);
        if (string.IsNullOrWhiteSpace(root))
        {
            return null;
        }

        return DriveInfo.GetDrives().FirstOrDefault(d => d.Name.Equals(root, StringComparison.OrdinalIgnoreCase));
    }
}
