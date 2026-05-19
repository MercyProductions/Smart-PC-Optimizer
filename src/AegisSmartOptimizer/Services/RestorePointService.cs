using System.IO;
using AegisSmartOptimizer.Data;

namespace AegisSmartOptimizer.Services;

public sealed class RestorePointService
{
    private readonly ProcessRunner _runner;
    private readonly AppDataStore _store;
    private readonly LoggingService _logger;

    public RestorePointService(ProcessRunner runner, AppDataStore store, LoggingService logger)
    {
        _runner = runner;
        _store = store;
        _logger = logger;
    }

    public async Task<string> CreateRestorePointAsync(string reason)
    {
        await _logger.InfoAsync($"Restore point requested: {reason}");
        var script = $"Checkpoint-Computer -Description 'Aegis Smart Optimizer - {EscapePowerShell(reason)}' -RestorePointType MODIFY_SETTINGS";
        var result = await _runner.RunPowerShellAsync(script, 180000);
        var status = result.ExitCode == 0
            ? "Restore point request completed."
            : "Restore point could not be created. Run as administrator and ensure System Protection is enabled.";
        await _logger.InfoAsync($"{status} {result.Output}");
        return $"{status}{Environment.NewLine}{result.Output}";
    }

    public async Task<string> BackupRegistryKeyAsync(string keyPath, string name)
    {
        Directory.CreateDirectory(_store.BackupPath);
        var file = Path.Combine(_store.BackupPath, $"{DateTimeOffset.Now:yyyyMMdd-HHmmss}-{SafeName(name)}.reg");
        var result = await _runner.RunAsync("reg.exe", $"export \"{keyPath}\" \"{file}\" /y");
        await _logger.InfoAsync($"Registry backup {keyPath} -> {file}: exit {result.ExitCode}");
        return file;
    }

    private static string EscapePowerShell(string value) => value.Replace("'", "''");

    private static string SafeName(string value)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(c, '-');
        }

        return value;
    }
}
