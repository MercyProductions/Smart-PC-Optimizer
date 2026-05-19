using System.IO;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class SafetyPolicyService
{
    public IReadOnlyList<string> ProtectedUserRoots => GetProtectedUserRoots();
    public IReadOnlyList<string> SafeCleanupRoots => GetSafeCleanupRoots();

    public SafetyDecision ValidateCleanupTarget(CleanupTarget target)
    {
        if (target.Kind == CleanupCategoryKind.RecycleBin)
        {
            return SafetyDecision.Allow("Recycle Bin is an explicit Windows-managed cleanup location.");
        }

        if (string.IsNullOrWhiteSpace(target.RootPath))
        {
            return SafetyDecision.Block("Cleanup target has no root path.");
        }

        var root = NormalizePath(target.RootPath);
        if (IsProtectedUserContent(root))
        {
            return SafetyDecision.Block("Target is inside protected user content.");
        }

        if (!IsKnownCleanupRoot(root))
        {
            return SafetyDecision.Block("Target root is not in the Aegis safe cleanup allow-list.");
        }

        return SafetyDecision.Allow("Target root is in the Aegis cleanup allow-list.");
    }

    public SafetyDecision ValidateCleanupFile(CleanupTarget target, string filePath)
    {
        var rootDecision = ValidateCleanupTarget(target);
        if (!rootDecision.IsAllowed)
        {
            return rootDecision;
        }

        var root = NormalizePath(target.RootPath);
        var file = NormalizePath(filePath);
        if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            return SafetyDecision.Block("File is outside the selected cleanup root.");
        }

        if (IsProtectedUserContent(file))
        {
            return SafetyDecision.Block("File is inside a protected user folder.");
        }

        return SafetyDecision.Allow("File is inside an allowed cleanup root.");
    }

    public bool IsKnownCleanupRoot(string path)
    {
        var normalized = NormalizePath(path);
        return SafeCleanupRoots
            .Select(NormalizePath)
            .Any(root => normalized.StartsWith(root, StringComparison.OrdinalIgnoreCase));
    }

    public bool IsProtectedUserContent(string path)
    {
        var normalized = NormalizePath(path);
        return ProtectedUserRoots
            .Where(folder => !string.IsNullOrWhiteSpace(folder))
            .Select(NormalizePath)
            .Any(folder => normalized.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
    }

    public string BuildSafetyAuditText()
    {
        return string.Join(Environment.NewLine,
            "Aegis safety policy:",
            "Allowed cleanup roots:",
            string.Join(Environment.NewLine, SafeCleanupRoots.Select(path => $"  - {path}")),
            "Protected user roots:",
            string.Join(Environment.NewLine, ProtectedUserRoots.Select(path => $"  - {path}")),
            "Unknown folders are blocked by default.");
    }

    public static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        if (path.StartsWith("HKCU", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("HKLM", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("Clipboard", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        try
        {
            var full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return full + Path.DirectorySeparatorChar;
        }
        catch
        {
            return path;
        }
    }

    private static IReadOnlyList<string> GetSafeCleanupRoots()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var commonData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

        return
        [
            Path.GetTempPath(),
            Path.Combine(windows, "Temp"),
            Path.Combine(windows, "Minidump"),
            Path.Combine(local, "CrashDumps"),
            Path.Combine(local, "Microsoft", "Windows", "WER"),
            Path.Combine(commonData, "Microsoft", "Windows", "WER"),
            Path.Combine(commonData, "Microsoft", "Windows", "DeliveryOptimization", "Cache"),
            Path.Combine(local, "Microsoft", "Windows", "Explorer"),
            Path.Combine(local, "D3DSCache"),
            Path.Combine(local, "Microsoft", "Edge", "User Data", "Default", "Cache"),
            Path.Combine(local, "Google", "Chrome", "User Data", "Default", "Cache"),
            Path.Combine(roaming, "Mozilla", "Firefox", "Profiles")
        ];
    }

    private static IReadOnlyList<string> GetProtectedUserRoots()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return
        [
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            Path.Combine(profile, "Downloads"),
            Path.Combine(profile, "Games"),
            Path.Combine(profile, "Saved Games"),
            Path.Combine(profile, "OneDrive", "Desktop"),
            Path.Combine(profile, "OneDrive", "Documents"),
            Path.Combine(profile, "OneDrive", "Pictures")
        ];
    }
}

public sealed record SafetyDecision(bool IsAllowed, string Reason)
{
    public static SafetyDecision Allow(string reason) => new(true, reason);
    public static SafetyDecision Block(string reason) => new(false, reason);
}
