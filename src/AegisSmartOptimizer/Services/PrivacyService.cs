using System.IO;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using Microsoft.Win32;

namespace AegisSmartOptimizer.Services;

public sealed class PrivacyService
{
    private readonly AppDataStore _store;
    private readonly RestorePointService _restorePointService;
    private readonly ProcessRunner _runner;
    private readonly LoggingService _logger;

    public PrivacyService(AppDataStore store, RestorePointService restorePointService, ProcessRunner runner, LoggingService logger)
    {
        _store = store;
        _restorePointService = restorePointService;
        _runner = runner;
        _logger = logger;
    }

    public Task<List<CleanupTarget>> ScanAsync()
    {
        return Task.Run(() =>
        {
            var targets = new List<CleanupTarget>();
            var recent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
            if (Directory.Exists(recent))
            {
                var files = Directory.EnumerateFiles(recent, "*.lnk").Take(1000).ToList();
                if (files.Count > 0)
                {
                    targets.Add(new CleanupTarget
                    {
                        Kind = CleanupCategoryKind.Privacy,
                        Category = "Recent files list",
                        Description = "Explorer shortcut history only. Original documents are not touched.",
                        RootPath = recent,
                        FilePaths = files,
                        FileCount = files.Count,
                        EstimatedBytes = files.Sum(GetFileSizeSafe),
                        RiskLevel = RiskLevel.Low,
                        RequiresExplicitConsent = false,
                        IsSelected = true
                    });
                }
            }

            AddRegistryHistoryTarget(targets, "Run history", @"Software\Microsoft\Windows\CurrentVersion\Explorer\RunMRU");
            AddRegistryHistoryTarget(targets, "Explorer address history", @"Software\Microsoft\Windows\CurrentVersion\Explorer\TypedPaths");

            targets.Add(new CleanupTarget
            {
                Kind = CleanupCategoryKind.Privacy,
                Category = "Clipboard content",
                Description = "Clears current clipboard text/image content. Does not remove saved passwords.",
                RootPath = "Clipboard",
                FileCount = 1,
                EstimatedBytes = 0,
                RiskLevel = RiskLevel.Low,
                RequiresExplicitConsent = false
            });

            return targets;
        });
    }

    public async Task<string> CleanAsync(IEnumerable<CleanupTarget> targets, bool createRestorePoint, bool dryRun = false)
    {
        var selected = targets.Where(t => t.IsSelected).ToList();
        if (selected.Count == 0)
        {
            return "No privacy items selected.";
        }

        if (dryRun)
        {
            var preview = selected.Select(t => $"Dry run: would clear {t.Category} ({t.FileCount} item(s)).");
            return string.Join(Environment.NewLine, preview);
        }

        if (createRestorePoint)
        {
            await _restorePointService.CreateRestorePointAsync("Privacy cleanup");
        }

        var messages = new List<string>();
        foreach (var target in selected)
        {
            switch (target.Category)
            {
                case "Recent files list":
                    foreach (var file in target.FilePaths)
                    {
                        TryDelete(file);
                    }

                    messages.Add("Recent files list cleared.");
                    break;

                case "Run history":
                    await BackupAndClearRegistryKeyAsync(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\RunMRU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\RunMRU", target.Category);
                    messages.Add("Run history cleared.");
                    break;

                case "Explorer address history":
                    await BackupAndClearRegistryKeyAsync(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\TypedPaths", @"Software\Microsoft\Windows\CurrentVersion\Explorer\TypedPaths", target.Category);
                    messages.Add("Explorer address history cleared.");
                    break;

                case "Clipboard content":
                    await _runner.RunAsync("cmd.exe", "/c echo off | clip");
                    messages.Add("Clipboard content cleared.");
                    break;
            }
        }

        var details = string.Join(Environment.NewLine, messages);
        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = "Privacy cleanup",
            Category = "Privacy",
            Details = details,
            HasRollback = selected.Any(t => t.Category.Contains("history", StringComparison.OrdinalIgnoreCase))
        });
        await _store.SaveActionLogAsync("privacy-cleanup", new { CompletedAt = DateTimeOffset.Now, Messages = messages });
        await _logger.InfoAsync(details);
        return details;
    }

    private async Task BackupAndClearRegistryKeyAsync(string exportPath, string openPath, string name)
    {
        var backup = await _restorePointService.BackupRegistryKeyAsync(exportPath, name);
        using var key = Registry.CurrentUser.OpenSubKey(openPath, writable: true);
        if (key is null)
        {
            return;
        }

        var values = key.GetValueNames().Select(v => new
        {
            Name = v,
            Value = key.GetValue(v)?.ToString(),
            Kind = key.GetValueKind(v).ToString()
        }).ToList();

        foreach (var valueName in key.GetValueNames())
        {
            key.DeleteValue(valueName, throwOnMissingValue: false);
        }

        await _store.AddRollbackRecordAsync(new RollbackRecord
        {
            ActionKind = RollbackActionKind.PrivacyRegistryRestore,
            Name = name,
            OriginalLocation = exportPath,
            BackupLocation = backup,
            Payload = System.Text.Json.JsonSerializer.Serialize(values),
            Applied = false
        });
    }

    private static void AddRegistryHistoryTarget(List<CleanupTarget> targets, string category, string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path, writable: false);
        if (key is null || key.GetValueNames().Length == 0)
        {
            return;
        }

        targets.Add(new CleanupTarget
        {
            Kind = CleanupCategoryKind.Privacy,
            Category = category,
            Description = "Registry-backed Explorer history. Aegis exports a backup before clearing.",
            RootPath = $@"HKCU\{path}",
            FileCount = key.GetValueNames().Length,
            EstimatedBytes = 0,
            RiskLevel = RiskLevel.Low,
            RequiresExplicitConsent = false,
            IsSelected = true
        });
    }

    private static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch
        {
            // Recent item may be in use or protected.
        }
    }

    private static long GetFileSizeSafe(string file)
    {
        try
        {
            return new FileInfo(file).Length;
        }
        catch
        {
            return 0;
        }
    }
}
