using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Utilities;
using Microsoft.Win32;

namespace AegisSmartOptimizer.Services;

public sealed class StartupService
{
    private readonly AppDataStore _store;
    private readonly RestorePointService _restorePointService;
    private readonly ProcessRunner _runner;
    private readonly LoggingService _logger;

    public StartupService(AppDataStore store, RestorePointService restorePointService, ProcessRunner runner, LoggingService logger)
    {
        _store = store;
        _restorePointService = restorePointService;
        _runner = runner;
        _logger = logger;
    }

    public async Task<List<StartupItem>> GetStartupItemsAsync()
    {
        var items = new List<StartupItem>();
        items.AddRange(ReadRegistryRunItems(Registry.CurrentUser, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Run", writable: false));
        items.AddRange(ReadRegistryRunItems(Registry.LocalMachine, "HKLM", @"Software\Microsoft\Windows\CurrentVersion\Run", writable: false));
        items.AddRange(ReadRegistryRunItems(Registry.LocalMachine, "HKLM", @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", writable: false));
        items.AddRange(ReadStartupFolder(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "User startup folder"));
        items.AddRange(ReadStartupFolder(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "All users startup folder"));
        items.AddRange(await ReadScheduledLogonTasksAsync());

        return items
            .GroupBy(i => $"{i.SourceKind}:{i.Name}:{i.SourceLocation}", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(i => ImpactRank(i.EstimatedImpact))
            .ThenBy(i => i.Name)
            .ToList();
    }

    public async Task<string> DisableAsync(StartupItem item, bool createRestorePoint, bool dryRun = false)
    {
        if (dryRun)
        {
            return $"Dry run: would disable startup item '{item.Name}' from {item.Source}. No registry, shortcut, or scheduled task changes were made.";
        }

        if (createRestorePoint)
        {
            await _restorePointService.CreateRestorePointAsync($"Disable startup item {item.Name}");
        }

        await _logger.InfoAsync($"Disabling startup item: {item.Name} ({item.Source})");

        return item.SourceKind switch
        {
            StartupSourceKind.RegistryRun => await DisableRegistryItemAsync(item),
            StartupSourceKind.StartupFolder => await DisableStartupFolderItemAsync(item),
            StartupSourceKind.ScheduledTask => await DisableScheduledTaskAsync(item),
            _ => "Unsupported startup source."
        };
    }

    public async Task<string> EnableScheduledTaskAsync(StartupItem item)
    {
        if (item.SourceKind != StartupSourceKind.ScheduledTask)
        {
            return "Only scheduled task startup items can be re-enabled directly from this view. Other rollback records appear on History.";
        }

        var result = await _runner.RunAsync("schtasks.exe", $"/Change /TN \"{item.SourceLocation}\" /Enable");
        await _logger.InfoAsync($"Enable scheduled task {item.SourceLocation}: {result.ExitCode}");
        return result.ExitCode == 0 ? "Scheduled task enabled." : result.Output;
    }

    private IEnumerable<StartupItem> ReadRegistryRunItems(RegistryKey hive, string hiveName, string subKey, bool writable)
    {
        using var key = hive.OpenSubKey(subKey, writable);
        if (key is null)
        {
            yield break;
        }

        foreach (var valueName in key.GetValueNames())
        {
            var value = key.GetValue(valueName)?.ToString() ?? string.Empty;
            var executable = ExtractExecutablePath(value);
            yield return new StartupItem
            {
                Name = valueName,
                Path = value,
                Publisher = GetPublisher(executable),
                SourceKind = StartupSourceKind.RegistryRun,
                Source = $"{hiveName} Run",
                SourceLocation = $"{hiveName}\\{subKey}|{valueName}",
                EstimatedImpact = EstimateStartupImpact(value, executable),
                RiskLevel = IsMicrosoftPath(executable) ? RiskLevel.Medium : RiskLevel.Low,
                Recommendation = BuildStartupRecommendation(valueName, executable),
                IsEnabled = true
            };
        }
    }

    private static IEnumerable<StartupItem> ReadStartupFolder(string folder, string source)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            yield break;
        }

        foreach (var file in Directory.EnumerateFiles(folder))
        {
            var executable = ExtractExecutablePath(file);
            yield return new StartupItem
            {
                Name = Path.GetFileNameWithoutExtension(file),
                Path = file,
                Publisher = GetPublisher(executable),
                SourceKind = StartupSourceKind.StartupFolder,
                Source = source,
                SourceLocation = file,
                EstimatedImpact = EstimateStartupImpact(file, executable),
                RiskLevel = RiskLevel.Low,
                Recommendation = "Disable if you do not need it immediately after sign-in.",
                IsEnabled = !file.EndsWith(".aegisdisabled", StringComparison.OrdinalIgnoreCase)
            };
        }
    }

    private async Task<IEnumerable<StartupItem>> ReadScheduledLogonTasksAsync()
    {
        const string script = """
            $tasks = Get-ScheduledTask -ErrorAction SilentlyContinue |
              Where-Object { $_.Triggers | Where-Object { $_.TriggerType -eq 'Logon' } } |
              Select-Object TaskName,TaskPath,State,@{Name='Actions';Expression={($_.Actions | ForEach-Object { $_.Execute + ' ' + $_.Arguments }) -join '; '}}
            $tasks | ConvertTo-Json -Depth 4
            """;

        var result = await _runner.RunPowerShellAsync(script, 60000);
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.Output))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(result.Output);
            var root = document.RootElement.ValueKind == JsonValueKind.Array
                ? document.RootElement.EnumerateArray().ToList()
                : new List<JsonElement> { document.RootElement };

            return root.Select(task =>
            {
                var name = GetJsonString(task, "TaskName");
                var path = GetJsonString(task, "TaskPath");
                var actions = GetJsonString(task, "Actions");
                var state = GetJsonString(task, "State");
                var fullName = $"{path}{name}".Replace("\\\\", "\\");
                var executable = ExtractExecutablePath(actions);

                return new StartupItem
                {
                    Name = name,
                    Path = actions,
                    Publisher = GetPublisher(executable),
                    SourceKind = StartupSourceKind.ScheduledTask,
                    Source = "Scheduled task logon trigger",
                    SourceLocation = fullName,
                    EstimatedImpact = EstimateStartupImpact(actions, executable),
                    RiskLevel = IsMicrosoftPath(executable) ? RiskLevel.Medium : RiskLevel.Low,
                    Recommendation = IsMicrosoftPath(executable)
                        ? "Microsoft task detected. Review only; do not disable unless you know the workflow."
                        : "Review this logon task if startup feels slow.",
                    IsEnabled = !state.Equals("Disabled", StringComparison.OrdinalIgnoreCase)
                };
            }).ToList();
        }
        catch
        {
            return [];
        }
    }

    private async Task<string> DisableRegistryItemAsync(StartupItem item)
    {
        var parts = item.SourceLocation.Split('|', 2);
        if (parts.Length != 2)
        {
            return "Registry startup item location could not be parsed.";
        }

        var valueName = parts[1];
        var keyPath = parts[0];
        var registryPath = keyPath.StartsWith("HKCU", StringComparison.OrdinalIgnoreCase)
            ? keyPath.Replace(@"HKCU\", string.Empty)
            : keyPath.Replace(@"HKLM\", string.Empty);

        var hive = keyPath.StartsWith("HKCU", StringComparison.OrdinalIgnoreCase)
            ? Registry.CurrentUser
            : Registry.LocalMachine;

        await _restorePointService.BackupRegistryKeyAsync(keyPath.Replace("HKCU", "HKEY_CURRENT_USER").Replace("HKLM", "HKEY_LOCAL_MACHINE"), $"startup-{item.Name}");

        using var key = hive.OpenSubKey(registryPath, writable: true);
        if (key is null)
        {
            return "Registry key was not found.";
        }

        var value = key.GetValue(valueName);
        var kind = key.GetValueKind(valueName);
        if (value is null)
        {
            return "Startup value was not found.";
        }

        var payload = JsonSerializer.Serialize(new RegistryStartupPayload
        {
            KeyPath = keyPath,
            ValueName = valueName,
            Value = value.ToString() ?? string.Empty,
            ValueKind = kind.ToString()
        });

        key.DeleteValue(valueName, throwOnMissingValue: false);

        await _store.AddRollbackRecordAsync(new RollbackRecord
        {
            ActionKind = RollbackActionKind.StartupRegistryRestore,
            Name = item.Name,
            OriginalLocation = item.SourceLocation,
            Payload = payload,
            Applied = false
        });

        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = $"Disabled startup item: {item.Name}",
            Category = "Startup",
            Details = item.SourceLocation,
            HasRollback = true
        });

        return "Startup registry entry disabled and rollback record created.";
    }

    private async Task<string> DisableStartupFolderItemAsync(StartupItem item)
    {
        if (!File.Exists(item.SourceLocation))
        {
            return "Startup shortcut was not found.";
        }

        Directory.CreateDirectory(_store.DisabledStartupPath);
        var backupPath = Path.Combine(_store.DisabledStartupPath, $"{Guid.NewGuid():N}-{Path.GetFileName(item.SourceLocation)}");
        File.Move(item.SourceLocation, backupPath);

        await _store.AddRollbackRecordAsync(new RollbackRecord
        {
            ActionKind = RollbackActionKind.StartupFolderRestore,
            Name = item.Name,
            OriginalLocation = item.SourceLocation,
            BackupLocation = backupPath,
            Applied = false
        });

        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = $"Disabled startup shortcut: {item.Name}",
            Category = "Startup",
            Details = item.SourceLocation,
            HasRollback = true
        });

        return "Startup shortcut moved to Aegis backup storage. Rollback is available in History.";
    }

    private async Task<string> DisableScheduledTaskAsync(StartupItem item)
    {
        var result = await _runner.RunAsync("schtasks.exe", $"/Change /TN \"{item.SourceLocation}\" /Disable");
        if (result.ExitCode == 0)
        {
            await _store.AddRollbackRecordAsync(new RollbackRecord
            {
                ActionKind = RollbackActionKind.ScheduledTaskEnable,
                Name = item.Name,
                OriginalLocation = item.SourceLocation,
                Applied = false
            });

            await _store.AddHistoryAsync(new HistoryRecord
            {
                Action = $"Disabled scheduled startup task: {item.Name}",
                Category = "Startup",
                Details = item.SourceLocation,
                HasRollback = true
            });

            return "Scheduled task disabled. Rollback is available in History.";
        }

        return result.Output;
    }

    private static string ExtractExecutablePath(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return string.Empty;
        }

        var quoted = Regex.Match(command, "^\\s*\"(?<path>[^\"]+)\"");
        if (quoted.Success)
        {
            return quoted.Groups["path"].Value;
        }

        var exe = Regex.Match(command, @"(?<path>[A-Za-z]:\\[^;\r\n]+?\.exe)", RegexOptions.IgnoreCase);
        if (exe.Success)
        {
            return exe.Groups["path"].Value;
        }

        return command.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
    }

    private static string GetPublisher(string executable)
    {
        try
        {
            if (File.Exists(executable))
            {
                return Formatters.SafeText(FileVersionInfo.GetVersionInfo(executable).CompanyName);
            }
        }
        catch
        {
            // File metadata is optional.
        }

        return "Unknown";
    }

    private static string EstimateStartupImpact(string command, string executable)
    {
        var lower = command.ToLowerInvariant();
        if (lower.Contains("updater") || lower.Contains("update") || lower.Contains("launcher"))
        {
            return "Medium";
        }

        try
        {
            if (File.Exists(executable) && new FileInfo(executable).Length > 100 * 1024 * 1024)
            {
                return "High";
            }
        }
        catch
        {
            // Ignore inaccessible file metadata.
        }

        return string.IsNullOrWhiteSpace(command) ? "Unknown" : "Low";
    }

    private static int ImpactRank(string impact) => impact switch
    {
        "High" => 3,
        "Medium" => 2,
        "Low" => 1,
        _ => 0
    };

    private static bool IsMicrosoftPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        return path.StartsWith(windows, StringComparison.OrdinalIgnoreCase)
               || path.Contains(@"\Microsoft\", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildStartupRecommendation(string name, string executable)
    {
        if (IsMicrosoftPath(executable))
        {
            return "Microsoft item. Review only; Aegis will not auto-disable it.";
        }

        if (name.Contains("update", StringComparison.OrdinalIgnoreCase) || name.Contains("launcher", StringComparison.OrdinalIgnoreCase))
        {
            return "Likely optional updater/launcher. Disable if you prefer faster sign-in.";
        }

        return "Keep enabled if you rely on it at sign-in; otherwise consider disabling.";
    }

    private static string GetJsonString(JsonElement element, string property)
    {
        return element.TryGetProperty(property, out var value) ? value.ToString() : string.Empty;
    }

    private sealed class RegistryStartupPayload
    {
        public string KeyPath { get; init; } = string.Empty;
        public string ValueName { get; init; } = string.Empty;
        public string Value { get; init; } = string.Empty;
        public string ValueKind { get; init; } = string.Empty;
    }
}
