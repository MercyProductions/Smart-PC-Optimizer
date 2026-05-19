using System.IO;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class AdvancedGamingOptimizationService
{
    private readonly ProcessRunner _runner;
    private readonly PowerPlanService _powerPlanService;

    public AdvancedGamingOptimizationService(ProcessRunner runner, PowerPlanService powerPlanService)
    {
        _runner = runner;
        _powerPlanService = powerPlanService;
    }

    public async Task<IReadOnlyList<GamingOptimizationFinding>> AnalyzeAsync()
    {
        var findings = new List<GamingOptimizationFinding>();
        findings.AddRange(DetectInstalledGameLaunchers());
        findings.AddRange(await DetectOverlayConflictsAsync());
        findings.AddRange(await DetectFullscreenOptimizationRisksAsync());
        findings.AddRange(await DetectLatencySuggestionsAsync());
        findings.Add(new GamingOptimizationFinding
        {
            Area = "Clean Launch Mode",
            Finding = "Optional mode available.",
            Recommendation = "Before launching a game, switch power profile and close only approved background apps.",
            RiskLevel = RiskLevel.Low
        });
        return findings;
    }

    public async Task<string> EnableCleanLaunchModeAsync(bool dryRun)
    {
        var power = await _powerPlanService.EnableGamingModeAsync(dryRun);
        return $"{power} Aegis did not close any background apps automatically.";
    }

    private static IEnumerable<GamingOptimizationFinding> DetectInstalledGameLaunchers()
    {
        var roots = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Epic Games"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Riot Games"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Battle.net")
        };

        foreach (var root in roots.Where(Directory.Exists))
        {
            yield return new GamingOptimizationFinding
            {
                Area = "Game detection",
                Finding = $"Detected {Path.GetFileName(root)}.",
                Recommendation = "Use Gaming profile and run readiness checks before protected multiplayer games.",
                RiskLevel = RiskLevel.Low,
                RequiresApproval = false
            };
        }
    }

    private async Task<IEnumerable<GamingOptimizationFinding>> DetectOverlayConflictsAsync()
    {
        const string script = """
            Get-Process -ErrorAction SilentlyContinue |
              Where-Object { $_.ProcessName -match 'Discord|obs|GameBar|steamwebhelper|NVIDIA Share|RadeonSoftware|Overwolf' } |
              Select-Object -ExpandProperty ProcessName
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        return result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(name => new GamingOptimizationFinding
            {
                Area = "Overlay conflict",
                Finding = $"{name} overlay/background component is running.",
                Recommendation = "Disable overlays per game if you see stutter, capture conflicts, or anti-cheat issues.",
                RiskLevel = RiskLevel.Medium
            })
            .ToList();
    }

    private async Task<IEnumerable<GamingOptimizationFinding>> DetectFullscreenOptimizationRisksAsync()
    {
        var gameDvr = await _runner.RunPowerShellAsync("""
            $value = Get-ItemProperty -Path HKCU:\System\GameConfigStore -Name GameDVR_Enabled -ErrorAction SilentlyContinue
            if ($null -ne $value.GameDVR_Enabled) { $value.GameDVR_Enabled } else { 'Unknown' }
            """, 30000);
        if (gameDvr.Output.Trim() == "1")
        {
            return
            [
                new GamingOptimizationFinding
                {
                    Area = "Fullscreen optimization",
                    Finding = "Game DVR appears enabled.",
                    Recommendation = "If latency matters, review Windows Gaming capture settings. Aegis will not change them automatically.",
                    RiskLevel = RiskLevel.Low
                }
            ];
        }

        return [];
    }

    private async Task<IEnumerable<GamingOptimizationFinding>> DetectLatencySuggestionsAsync()
    {
        var power = await _runner.RunAsync("powercfg.exe", "/getactivescheme", 30000);
        if (!power.Output.Contains("Performance", StringComparison.OrdinalIgnoreCase))
        {
            return
            [
                new GamingOptimizationFinding
                {
                    Area = "Latency",
                    Finding = "Active power plan is not a performance plan.",
                    Recommendation = "Use Gaming or Maximum Performance profile before demanding games.",
                    RiskLevel = RiskLevel.Low
                }
            ];
        }

        return [];
    }
}
