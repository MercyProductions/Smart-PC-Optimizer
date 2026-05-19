using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class AdvancedStartupAnalyzerService
{
    private readonly StartupService _startupService;
    private readonly ProcessRunner _runner;

    public AdvancedStartupAnalyzerService(StartupService startupService, ProcessRunner runner)
    {
        _startupService = startupService;
        _runner = runner;
    }

    public async Task<IReadOnlyList<StartupAnalysisItem>> AnalyzeAsync()
    {
        var startupItems = await _startupService.GetStartupItemsAsync();
        var bootMs = await ReadBootDurationMillisecondsAsync();
        var items = startupItems.Select(item =>
        {
            var impact = item.EstimatedImpact switch
            {
                "High" => 85,
                "Medium" => 55,
                "Low" => 25,
                _ => 10
            };

            return new StartupAnalysisItem
            {
                Name = item.Name,
                Group = ClassifyGroup(item),
                DependencyHint = BuildDependencyHint(item),
                TimingEstimate = EstimateTiming(item, bootMs),
                BootImpact = item.EstimatedImpact,
                SupportsDelayedStart = item.SourceKind == StartupSourceKind.ScheduledTask || item.SourceKind == StartupSourceKind.RegistryRun,
                Recommendation = item.Publisher.Contains("Microsoft", StringComparison.OrdinalIgnoreCase)
                    ? "Microsoft publisher detected. Review only."
                    : impact >= 55 ? "Candidate for delayed startup or disable after confirmation." : "Low boot impact.",
                ImpactScore = impact
            };
        });

        return items.OrderByDescending(i => i.ImpactScore).ToList();
    }

    private async Task<int> ReadBootDurationMillisecondsAsync()
    {
        const string script = """
            $event = Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-Diagnostics-Performance/Operational'; Id=100} -MaxEvents 1 -ErrorAction SilentlyContinue
            if ($event -and $event.Properties.Count -gt 6) { [int]$event.Properties[6].Value } else { 0 }
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        return int.TryParse(result.Output.Trim(), out var ms) ? ms : 0;
    }

    private static string ClassifyGroup(StartupItem item)
    {
        var text = $"{item.Name} {item.Path}".ToLowerInvariant();
        if (text.Contains("steam") || text.Contains("epic") || text.Contains("riot") || text.Contains("battle.net")) return "Game launcher";
        if (text.Contains("onedrive") || text.Contains("dropbox") || text.Contains("sync")) return "Cloud sync";
        if (text.Contains("update") || text.Contains("launcher")) return "Updater/launcher";
        if (text.Contains("security") || text.Contains("defender") || text.Contains("antivirus")) return "Security";
        if (text.Contains("driver") || text.Contains("nvidia") || text.Contains("amd") || text.Contains("intel")) return "Driver utility";
        return "General app";
    }

    private static string BuildDependencyHint(StartupItem item)
    {
        return item.SourceKind switch
        {
            StartupSourceKind.ScheduledTask => "Logon-trigger scheduled task; dependencies may include task conditions.",
            StartupSourceKind.RegistryRun => "Registry Run entry; dependency is usually the referenced executable.",
            StartupSourceKind.StartupFolder => "Startup folder shortcut; dependency follows shortcut target.",
            _ => "Unknown startup dependency."
        };
    }

    private static string EstimateTiming(StartupItem item, int bootMs)
    {
        if (bootMs <= 0)
        {
            return "Boot timing unavailable";
        }

        var share = item.EstimatedImpact switch
        {
            "High" => bootMs * 0.12,
            "Medium" => bootMs * 0.06,
            "Low" => bootMs * 0.02,
            _ => bootMs * 0.01
        };
        return $"{share / 1000:0.#} sec estimated contribution";
    }
}
