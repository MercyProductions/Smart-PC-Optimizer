using System.IO;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Services;

public sealed class DiagnosticsService
{
    private readonly ProcessRunner _runner;
    private readonly ServicesAnalyzer _servicesAnalyzer;

    public DiagnosticsService(ProcessRunner runner, ServicesAnalyzer servicesAnalyzer)
    {
        _runner = runner;
        _servicesAnalyzer = servicesAnalyzer;
    }

    public async Task<List<DiagnosticFinding>> RunAsync()
    {
        var findings = new List<DiagnosticFinding>
        {
            await CheckSecurityAsync(),
            await CheckWindowsUpdateAsync(),
            CheckStorage(),
            await CheckCorruptedSystemFileIndicatorsAsync()
        };

        var services = await _servicesAnalyzer.AnalyzeAsync();
        findings.Add(new DiagnosticFinding
        {
            Severity = services.Any(s => s.IsFailedOrStoppedAutoStart) ? RecommendationSeverity.Warning : RecommendationSeverity.Optional,
            Area = "Failed Services",
            Status = services.Any(s => s.IsFailedOrStoppedAutoStart) ? "Attention" : "Healthy",
            Details = services.Any(s => s.IsFailedOrStoppedAutoStart)
                ? $"{services.Count(s => s.IsFailedOrStoppedAutoStart)} auto-start service(s) are stopped or failing."
                : "No failed auto-start service findings in the current scan.",
            SafeRepairShortcut = "Review Services page"
        });

        findings.Add(await CheckCriticalEventsAsync());
        return findings;
    }

    private async Task<DiagnosticFinding> CheckSecurityAsync()
    {
        const string script = """
            $defender = Get-Service WinDefend -ErrorAction SilentlyContinue
            $firewall = Get-Service MpsSvc -ErrorAction SilentlyContinue
            "Defender=$($defender.Status); Firewall=$($firewall.Status)"
            """;
        var result = await _runner.RunPowerShellAsync(script, 60000);
        var healthy = result.Output.Contains("Defender=Running", StringComparison.OrdinalIgnoreCase)
                      && result.Output.Contains("Firewall=Running", StringComparison.OrdinalIgnoreCase);

        return new DiagnosticFinding
        {
            Severity = healthy ? RecommendationSeverity.Optional : RecommendationSeverity.Critical,
            Area = "Defender and Firewall",
            Status = healthy ? "Healthy" : "Attention",
            Details = string.IsNullOrWhiteSpace(result.Output) ? "Security service state could not be read." : result.Output.Trim(),
            SafeRepairShortcut = "Open Windows Security"
        };
    }

    private async Task<DiagnosticFinding> CheckWindowsUpdateAsync()
    {
        const string script = """
            $svc = Get-Service wuauserv -ErrorAction SilentlyContinue
            $hotfix = Get-HotFix | Sort-Object InstalledOn -Descending | Select-Object -First 1
            "Service=$($svc.Status); LastHotfix=$($hotfix.HotFixID) $($hotfix.InstalledOn.ToShortDateString())"
            """;
        var result = await _runner.RunPowerShellAsync(script, 60000);
        var healthy = result.Output.Contains("Service=Running", StringComparison.OrdinalIgnoreCase);
        return new DiagnosticFinding
        {
            Severity = healthy ? RecommendationSeverity.Optional : RecommendationSeverity.Warning,
            Area = "Windows Update",
            Status = healthy ? "Healthy" : "Attention",
            Details = result.Output.Trim(),
            SafeRepairShortcut = "Clear Update Cache"
        };
    }

    private static DiagnosticFinding CheckStorage()
    {
        var root = Path.GetPathRoot(Environment.SystemDirectory);
        var drive = string.IsNullOrWhiteSpace(root)
            ? null
            : DriveInfo.GetDrives().FirstOrDefault(d => d.Name.Equals(root, StringComparison.OrdinalIgnoreCase));
        var freePercent = drive is { IsReady: true } && drive.TotalSize > 0
            ? (double)drive.AvailableFreeSpace / drive.TotalSize * 100
            : 0;

        return new DiagnosticFinding
        {
            Severity = freePercent < 10 ? RecommendationSeverity.Critical : freePercent < 20 ? RecommendationSeverity.Warning : RecommendationSeverity.Optional,
            Area = "Storage Health",
            Status = freePercent < 20 ? "Attention" : "Healthy",
            Details = drive is null ? "System drive not available." : $"{Formatters.FormatBytes(drive.AvailableFreeSpace)} free on {drive.Name} ({freePercent:0.#}%).",
            SafeRepairShortcut = "Safe Cleanup"
        };
    }

    private async Task<DiagnosticFinding> CheckCriticalEventsAsync()
    {
        const string script = """
            $events = Get-WinEvent -FilterHashtable @{LogName='System'; Level=1; StartTime=(Get-Date).AddDays(-7)} -ErrorAction SilentlyContinue
            @($events).Count
            """;
        var result = await _runner.RunPowerShellAsync(script, 60000);
        var count = int.TryParse(result.Output.Trim(), out var parsed) ? parsed : 0;
        return new DiagnosticFinding
        {
            Severity = count > 0 ? RecommendationSeverity.Warning : RecommendationSeverity.Optional,
            Area = "Event Viewer",
            Status = count > 0 ? "Attention" : "Healthy",
            Details = $"{count} critical System event(s) found in the last 7 days.",
            SafeRepairShortcut = "Review Event Viewer"
        };
    }

    private async Task<DiagnosticFinding> CheckCorruptedSystemFileIndicatorsAsync()
    {
        const string script = """
            $path = Join-Path $env:windir 'Logs\CBS\CBS.log'
            if (Test-Path $path) {
              $recent = Select-String -Path $path -Pattern 'cannot repair|corrupt' -SimpleMatch -ErrorAction SilentlyContinue | Select-Object -Last 1
              if ($recent) { $recent.Line } else { 'No recent CBS corruption markers found by quick check.' }
            } else { 'CBS log not found.' }
            """;
        var result = await _runner.RunPowerShellAsync(script, 60000);
        var attention = result.Output.Contains("cannot repair", StringComparison.OrdinalIgnoreCase)
                        || result.Output.Contains("corrupt", StringComparison.OrdinalIgnoreCase);
        return new DiagnosticFinding
        {
            Severity = attention ? RecommendationSeverity.Warning : RecommendationSeverity.Optional,
            Area = "System Files",
            Status = attention ? "Attention" : "Healthy",
            Details = result.Output.Trim(),
            SafeRepairShortcut = "Run SFC / DISM"
        };
    }
}
