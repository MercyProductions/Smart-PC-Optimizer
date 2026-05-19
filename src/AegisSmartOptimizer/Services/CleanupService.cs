using System.IO;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class CleanupService
{
    private const int MaxFilesPerCategory = 2000;
    private readonly LoggingService _logger;
    private readonly AppDataStore _store;
    private readonly ProcessRunner _runner;
    private readonly SafetyPolicyService _safetyPolicy;

    public CleanupService(LoggingService logger, AppDataStore store, ProcessRunner runner, SafetyPolicyService safetyPolicy)
    {
        _logger = logger;
        _store = store;
        _runner = runner;
        _safetyPolicy = safetyPolicy;
    }

    public Task<List<CleanupTarget>> ScanAsync(bool includeBrowserCaches = true)
    {
        return Task.Run(() =>
        {
            var targets = new List<CleanupTarget>();

            AddPathTarget(targets, CleanupCategoryKind.UserTemp, "User temp files",
                "Temporary files created by applications in your user profile.",
                Path.GetTempPath(), "*.tmp", RiskLevel.Low, requiresConsent: false);

            AddPathTarget(targets, CleanupCategoryKind.WindowsTemp, "Windows temp files",
                "Temporary Windows files. Locked or active files are skipped.",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"), "*", RiskLevel.Low, requiresConsent: false);

            AddPathTarget(targets, CleanupCategoryKind.CrashDumps, "Crash dumps",
                "Old crash dumps and minidumps used for troubleshooting past crashes.",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps"), "*", RiskLevel.Low, requiresConsent: false);

            AddPathTarget(targets, CleanupCategoryKind.CrashDumps, "Windows minidumps",
                "Small kernel/user crash dumps kept by Windows after failures.",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump"), "*", RiskLevel.Medium, requiresConsent: false);

            AddPathTarget(targets, CleanupCategoryKind.WindowsErrorReports, "Windows error reports",
                "Archived Windows Error Reporting data from past application failures.",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "WER"), "*", RiskLevel.Low, requiresConsent: false);

            AddPathTarget(targets, CleanupCategoryKind.WindowsErrorReports, "System error reports",
                "Machine-level Windows Error Reporting queues and archives.",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "Windows", "WER"), "*", RiskLevel.Low, requiresConsent: false);

            AddPathTarget(targets, CleanupCategoryKind.DeliveryOptimization, "Delivery Optimization cache",
                "Cached Windows Update delivery files. Windows can recreate them when needed.",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "Windows", "DeliveryOptimization", "Cache"), "*", RiskLevel.Low, requiresConsent: false);

            AddPathTarget(targets, CleanupCategoryKind.ThumbnailCache, "Thumbnail cache",
                "Explorer thumbnail databases. They are rebuilt automatically.",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Explorer"), "thumbcache*.db", RiskLevel.Low, requiresConsent: false);

            AddPathTarget(targets, CleanupCategoryKind.DirectXShaderCache, "DirectX shader cache",
                "Cached graphics shaders. Games and apps can rebuild them.",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "D3DSCache"), "*", RiskLevel.Low, requiresConsent: false);

            AddRecycleBinTarget(targets);

            if (includeBrowserCaches)
            {
                AddBrowserTargets(targets);
            }

            return targets
                .Where(t => t.FileCount > 0 || t.EstimatedBytes > 0)
                .OrderByDescending(t => t.EstimatedBytes)
                .ToList();
        });
    }

    public Task<CleanupExecutionResult> PreviewAsync(IEnumerable<CleanupTarget> targets, bool allowBrowserCache)
    {
        return CleanAsync(targets, allowBrowserCache, dryRun: true);
    }

    public async Task<CleanupExecutionResult> CleanAsync(IEnumerable<CleanupTarget> targets, bool allowBrowserCache, bool dryRun = false)
    {
        var messages = new List<string>();
        var fixedItems = new List<string>();
        var skippedItems = new List<string>();
        var warnings = new List<string>();
        long bytesRecovered = 0;
        long estimatedBytes = 0;
        var filesDeleted = 0;
        var filesPreviewed = 0;

        foreach (var target in targets.Where(t => t.IsSelected))
        {
            if (target.RequiresExplicitConsent && !allowBrowserCache)
            {
                var message = $"Skipped {target.Category}: explicit browser consent was not granted.";
                messages.Add(message);
                skippedItems.Add(message);
                continue;
            }

            var targetDecision = _safetyPolicy.ValidateCleanupTarget(target);
            if (!targetDecision.IsAllowed)
            {
                var message = $"Skipped {target.Category}: {targetDecision.Reason}";
                messages.Add(message);
                skippedItems.Add(message);
                await _logger.WarnAsync(message);
                continue;
            }

            await _logger.InfoAsync($"{(dryRun ? "Dry-run cleanup preview" : "Cleanup started")} for {target.Category} at {target.RootPath}");

            if (target.Kind == CleanupCategoryKind.RecycleBin)
            {
                estimatedBytes += target.EstimatedBytes;
                filesPreviewed += target.FileCount;
                if (dryRun)
                {
                    messages.Add($"Dry run: Recycle Bin would be cleared ({target.SizeDisplay}).");
                    continue;
                }

                var result = await _runner.RunPowerShellAsync("Clear-RecycleBin -Force -ErrorAction SilentlyContinue", 120000);
                if (result.ExitCode == 0)
                {
                    fixedItems.Add("Recycle Bin cleared.");
                    messages.Add("Recycle Bin cleared.");
                    bytesRecovered += target.EstimatedBytes;
                }
                else
                {
                    var warning = $"Recycle Bin clear reported: {result.Output}";
                    warnings.Add(warning);
                    messages.Add(warning);
                }

                continue;
            }

            foreach (var file in target.FilePaths.ToList())
            {
                var fileDecision = _safetyPolicy.ValidateCleanupFile(target, file);
                if (!fileDecision.IsAllowed)
                {
                    var message = $"Skipped protected path: {file} ({fileDecision.Reason})";
                    skippedItems.Add(message);
                    messages.Add(message);
                    continue;
                }

                try
                {
                    var info = new FileInfo(file);
                    if (!info.Exists)
                    {
                        continue;
                    }

                    var length = info.Length;
                    estimatedBytes += length;
                    filesPreviewed++;

                    if (dryRun)
                    {
                        continue;
                    }

                    info.Attributes = FileAttributes.Normal;
                    info.Delete();
                    bytesRecovered += length;
                    filesDeleted++;
                }
                catch (Exception ex)
                {
                    var warning = $"Could not process {file}: {ex.Message}";
                    warnings.Add(warning);
                    await _logger.WarnAsync(warning);
                }
            }

            if (!dryRun)
            {
                RemoveEmptyDirectories(target.RootPath, isRoot: true);
            }

            messages.Add(dryRun
                ? $"Dry run: {target.Category} previewed {filesPreviewed} file(s) so far."
                : $"Cleaned {target.Category}: {filesDeleted} file(s) processed so far.");
        }

        var resultSummary = new CleanupExecutionResult
        {
            DryRun = dryRun,
            BytesRecovered = bytesRecovered,
            EstimatedBytes = estimatedBytes,
            FilesDeleted = filesDeleted,
            FilesPreviewed = filesPreviewed,
            FixedItems = fixedItems,
            SkippedItems = skippedItems,
            Warnings = warnings,
            Messages = messages
        };

        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = dryRun ? "Safe cleanup dry run" : "Safe cleanup",
            Category = "Cleanup",
            Details = string.Join(Environment.NewLine, messages),
            BytesRecovered = bytesRecovered,
            HasRollback = false
        });

        await _store.SaveActionLogAsync(dryRun ? "cleanup-dry-run" : "cleanup", new
        {
            CompletedAt = DateTimeOffset.Now,
            DryRun = dryRun,
            BytesRecovered = bytesRecovered,
            EstimatedBytes = estimatedBytes,
            FilesDeleted = filesDeleted,
            FilesPreviewed = filesPreviewed,
            Messages = messages,
            SkippedItems = skippedItems,
            Warnings = warnings
        });

        return resultSummary;
    }

    private static void AddPathTarget(List<CleanupTarget> targets, CleanupCategoryKind kind, string category, string description, string root, string searchPattern, RiskLevel risk, bool requiresConsent)
    {
        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
        {
            return;
        }

        var files = EnumerateFilesSafe(root, searchPattern).Take(MaxFilesPerCategory).ToList();
        if (files.Count == 0)
        {
            return;
        }

        targets.Add(new CleanupTarget
        {
            Kind = kind,
            Category = category,
            Description = description,
            RootPath = root,
            RiskLevel = risk,
            RequiresExplicitConsent = requiresConsent,
            FilePaths = files,
            FileCount = files.Count,
            EstimatedBytes = files.Sum(GetFileSizeSafe),
            IsSelected = !requiresConsent
        });
    }

    private static void AddBrowserTargets(List<CleanupTarget> targets)
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        AddPathTarget(targets, CleanupCategoryKind.BrowserCache, "Microsoft Edge cache",
            "Browser cache only. Cookies, saved passwords, and profile data are not selected.",
            Path.Combine(local, "Microsoft", "Edge", "User Data", "Default", "Cache"), "*", RiskLevel.Medium, requiresConsent: true);

        AddPathTarget(targets, CleanupCategoryKind.BrowserCache, "Google Chrome cache",
            "Browser cache only. Cookies, saved passwords, and profile data are not selected.",
            Path.Combine(local, "Google", "Chrome", "User Data", "Default", "Cache"), "*", RiskLevel.Medium, requiresConsent: true);

        var firefoxProfiles = Path.Combine(roaming, "Mozilla", "Firefox", "Profiles");
        if (Directory.Exists(firefoxProfiles))
        {
            foreach (var profile in Directory.EnumerateDirectories(firefoxProfiles))
            {
                AddPathTarget(targets, CleanupCategoryKind.BrowserCache, $"Firefox cache ({Path.GetFileName(profile)})",
                    "Firefox cache only. Cookies and saved passwords are not selected.",
                    Path.Combine(profile, "cache2"), "*", RiskLevel.Medium, requiresConsent: true);
            }
        }
    }

    private static void AddRecycleBinTarget(List<CleanupTarget> targets)
    {
        var root = Path.GetPathRoot(Environment.SystemDirectory);
        if (string.IsNullOrWhiteSpace(root))
        {
            return;
        }

        var recycle = Path.Combine(root, "$Recycle.Bin");
        if (!Directory.Exists(recycle))
        {
            return;
        }

        var files = EnumerateFilesSafe(recycle, "*").Take(MaxFilesPerCategory).ToList();
        if (files.Count == 0)
        {
            return;
        }

        targets.Add(new CleanupTarget
        {
            Kind = CleanupCategoryKind.RecycleBin,
            Category = "Recycle Bin",
            Description = "Deleted files currently held in the Recycle Bin.",
            RootPath = recycle,
            FilePaths = files,
            FileCount = files.Count,
            EstimatedBytes = files.Sum(GetFileSizeSafe),
            RiskLevel = RiskLevel.Low,
            RequiresExplicitConsent = false,
            IsSelected = true
        });
    }

    private static IEnumerable<string> EnumerateFilesSafe(string root, string searchPattern)
    {
        var pending = new Stack<string>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            IEnumerable<string> files = [];
            IEnumerable<string> directories = [];

            try
            {
                files = Directory.EnumerateFiles(current, searchPattern);
            }
            catch
            {
                // Ignore inaccessible locations.
            }

            foreach (var file in files)
            {
                yield return file;
            }

            try
            {
                directories = Directory.EnumerateDirectories(current);
            }
            catch
            {
                // Ignore inaccessible locations.
            }

            foreach (var directory in directories)
            {
                pending.Push(directory);
            }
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

    private static void RemoveEmptyDirectories(string root, bool isRoot = false)
    {
        if (!Directory.Exists(root))
        {
            return;
        }

        foreach (var directory in Directory.EnumerateDirectories(root).ToList())
        {
            RemoveEmptyDirectories(directory);
        }

        try
        {
            if (!isRoot && !Directory.EnumerateFileSystemEntries(root).Any())
            {
                Directory.Delete(root);
            }
        }
        catch
        {
            // Locked or protected directories can stay.
        }
    }
}
