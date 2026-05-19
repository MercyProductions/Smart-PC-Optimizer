using System.IO;
using System.Text.Json;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using Microsoft.Win32;

namespace AegisSmartOptimizer.Services;

public sealed class RollbackService
{
    private readonly AppDataStore _store;
    private readonly ProcessRunner _runner;
    private readonly LoggingService _logger;

    public RollbackService(AppDataStore store, ProcessRunner runner, LoggingService logger)
    {
        _store = store;
        _runner = runner;
        _logger = logger;
    }

    public async Task<string> ApplyAsync(RollbackRecord record)
    {
        var message = record.ActionKind switch
        {
            RollbackActionKind.StartupRegistryRestore => RestoreStartupRegistry(record),
            RollbackActionKind.StartupFolderRestore => RestoreStartupFolder(record),
            RollbackActionKind.ScheduledTaskEnable => await EnableScheduledTaskAsync(record),
            RollbackActionKind.ServiceStartupRestore => await RestoreServiceStartupModeAsync(record),
            RollbackActionKind.PowerPlanRestore => await RestorePowerPlanAsync(record),
            RollbackActionKind.PrivacyRegistryRestore => await ImportRegistryBackupAsync(record),
            _ => "Rollback action is not supported."
        };

        if (!message.StartsWith("Could not", StringComparison.OrdinalIgnoreCase))
        {
            var records = await _store.LoadRollbackRecordsAsync();
            var stored = records.FirstOrDefault(r => r.Id == record.Id);
            if (stored is not null)
            {
                stored.Applied = true;
                await _store.UpdateRollbackRecordsAsync(records);
            }
        }

        await _logger.InfoAsync($"Rollback {record.Name}: {message}");
        return message;
    }

    private static string RestoreStartupRegistry(RollbackRecord record)
    {
        var payload = JsonSerializer.Deserialize<RegistryStartupPayload>(record.Payload);
        if (payload is null)
        {
            return "Could not parse registry rollback payload.";
        }

        var keyPath = payload.KeyPath.StartsWith("HKCU", StringComparison.OrdinalIgnoreCase)
            ? payload.KeyPath.Replace(@"HKCU\", string.Empty)
            : payload.KeyPath.Replace(@"HKLM\", string.Empty);
        var hive = payload.KeyPath.StartsWith("HKCU", StringComparison.OrdinalIgnoreCase)
            ? Registry.CurrentUser
            : Registry.LocalMachine;

        using var key = hive.OpenSubKey(keyPath, writable: true) ?? hive.CreateSubKey(keyPath, writable: true);
        key.SetValue(payload.ValueName, payload.Value, ParseRegistryValueKind(payload.ValueKind));
        return "Startup registry value restored.";
    }

    private static string RestoreStartupFolder(RollbackRecord record)
    {
        if (!File.Exists(record.BackupLocation))
        {
            return "Could not restore startup shortcut because the backup file is missing.";
        }

        Directory.CreateDirectory(Path.GetDirectoryName(record.OriginalLocation)!);
        File.Move(record.BackupLocation, record.OriginalLocation, overwrite: true);
        return "Startup shortcut restored.";
    }

    private async Task<string> EnableScheduledTaskAsync(RollbackRecord record)
    {
        var result = await _runner.RunAsync("schtasks.exe", $"/Change /TN \"{record.OriginalLocation}\" /Enable");
        return result.ExitCode == 0 ? "Scheduled task re-enabled." : $"Could not re-enable scheduled task: {result.Output}";
    }

    private async Task<string> RestorePowerPlanAsync(RollbackRecord record)
    {
        var result = await _runner.RunAsync("powercfg.exe", $"/setactive {record.OriginalLocation}");
        return result.ExitCode == 0 ? "Power plan restored." : $"Could not restore power plan: {result.Output}";
    }

    private async Task<string> RestoreServiceStartupModeAsync(RollbackRecord record)
    {
        var result = await _runner.RunAsync("sc.exe", $"config \"{record.OriginalLocation}\" start= {ToScMode(record.Payload)}");
        return result.ExitCode == 0 ? "Service startup mode restored." : $"Could not restore service startup mode: {result.Output}";
    }

    private async Task<string> ImportRegistryBackupAsync(RollbackRecord record)
    {
        if (string.IsNullOrWhiteSpace(record.BackupLocation) || !File.Exists(record.BackupLocation))
        {
            return "Could not import registry backup because the .reg file is missing.";
        }

        var result = await _runner.RunAsync("reg.exe", $"import \"{record.BackupLocation}\"");
        return result.ExitCode == 0 ? "Registry history backup restored." : $"Could not import registry backup: {result.Output}";
    }

    private static RegistryValueKind ParseRegistryValueKind(string kind)
    {
        return Enum.TryParse<RegistryValueKind>(kind, out var parsed) ? parsed : RegistryValueKind.String;
    }

    private static string ToScMode(string mode)
    {
        if (mode.Equals("Automatic", StringComparison.OrdinalIgnoreCase) || mode.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return "auto";
        }

        if (mode.Equals("Disabled", StringComparison.OrdinalIgnoreCase))
        {
            return "disabled";
        }

        return "demand";
    }

    private sealed class RegistryStartupPayload
    {
        public string KeyPath { get; init; } = string.Empty;
        public string ValueName { get; init; } = string.Empty;
        public string Value { get; init; } = string.Empty;
        public string ValueKind { get; init; } = string.Empty;
    }
}
