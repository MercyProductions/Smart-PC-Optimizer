using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class WindowsRepairService
{
    private readonly ProcessRunner _runner;
    private readonly LoggingService _logger;
    private readonly AppDataStore _store;

    public WindowsRepairService(ProcessRunner runner, LoggingService logger, AppDataStore store)
    {
        _runner = runner;
        _logger = logger;
        _store = store;
    }

    public Task<RepairCommandResult> FlushDnsAsync() =>
        RunCommandAsync("Flush DNS", "cmd.exe", "/c ipconfig /flushdns", false);

    public Task<RepairCommandResult> ResetWinsockAsync() =>
        RunCommandAsync("Reset Winsock", "cmd.exe", "/c netsh winsock reset", true);

    public Task<RepairCommandResult> RunSfcAsync() =>
        RunCommandAsync("SFC Scan", "cmd.exe", "/c sfc /scannow", true, 1800000);

    public Task<RepairCommandResult> RunDismRestoreHealthAsync() =>
        RunCommandAsync("DISM RestoreHealth", "cmd.exe", "/c DISM /Online /Cleanup-Image /RestoreHealth", true, 1800000);

    public Task<RepairCommandResult> RestartExplorerAsync() =>
        RunCommandAsync("Restart Explorer", "cmd.exe", "/c taskkill /f /im explorer.exe & start explorer.exe", false);

    public Task<RepairCommandResult> RebuildIconCacheAsync()
    {
        const string command = "/c taskkill /f /im explorer.exe & del /a /q \"%LocalAppData%\\IconCache.db\" & del /a /q \"%LocalAppData%\\Microsoft\\Windows\\Explorer\\iconcache*\" & start explorer.exe";
        return RunCommandAsync("Rebuild Icon Cache", "cmd.exe", command, false);
    }

    public async Task<RepairCommandResult> ClearWindowsUpdateCacheAsync()
    {
        const string script = """
            $ErrorActionPreference = 'Continue'
            Stop-Service wuauserv,bits -Force -ErrorAction SilentlyContinue
            $download = Join-Path $env:windir 'SoftwareDistribution\Download'
            if (Test-Path $download) {
              Get-ChildItem $download -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
            }
            Start-Service bits -ErrorAction SilentlyContinue
            Start-Service wuauserv -ErrorAction SilentlyContinue
            "Windows Update download cache clear attempt completed."
            """;

        var result = await _runner.RunPowerShellAsync(script, 300000);
        return await RecordResultAsync("Clear Windows Update Cache", result.ExitCode, result.Output, true);
    }

    public RepairCommandResult CheckDiskSuggestion()
    {
        return new RepairCommandResult
        {
            Name = "Check Disk Suggestion",
            ExitCode = 0,
            RequiresAdminHint = true,
            Output = "Aegis does not force CHKDSK. To schedule a scan for the system drive, open an elevated terminal and run: chkdsk C: /scan"
        };
    }

    private async Task<RepairCommandResult> RunCommandAsync(string name, string fileName, string arguments, bool requiresAdminHint, int timeoutMilliseconds = 300000)
    {
        await _logger.InfoAsync($"Repair command started: {name}");
        var result = await _runner.RunAsync(fileName, arguments, timeoutMilliseconds);
        return await RecordResultAsync(name, result.ExitCode, result.Output, requiresAdminHint);
    }

    private async Task<RepairCommandResult> RecordResultAsync(string name, int exitCode, string output, bool requiresAdminHint)
    {
        var repairResult = new RepairCommandResult
        {
            Name = name,
            ExitCode = exitCode,
            Output = string.IsNullOrWhiteSpace(output) ? "Command completed without console output." : output,
            RequiresAdminHint = requiresAdminHint
        };

        await _logger.InfoAsync($"Repair command completed: {name} exit {exitCode}");
        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = name,
            Category = "Repair",
            Details = repairResult.Output,
            HasRollback = false
        });
        await _store.SaveActionLogAsync($"repair-{name}", repairResult);
        return repairResult;
    }
}
