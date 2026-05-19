using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Storage;

public sealed class AdvancedStorageIntelligenceService
{
    public IReadOnlyList<AegisStorageIntelligenceFinding> Analyze(IReadOnlyDictionary<string, double> signals)
    {
        var findings = new List<AegisStorageIntelligenceFinding>();
        AddDrivePressure(findings);
        AddSignalBasedFindings(findings, signals);
        return findings.OrderByDescending(item => item.EstimatedBytes).ThenBy(item => item.Kind).ToList();
    }

    private static void AddDrivePressure(List<AegisStorageIntelligenceFinding> findings)
    {
        foreach (var drive in DriveInfo.GetDrives().Where(drive => drive.IsReady && drive.DriveType == DriveType.Fixed))
        {
            var usedPercent = drive.TotalSize <= 0 ? 0 : (1 - drive.AvailableFreeSpace / (double)drive.TotalSize) * 100;
            var freeGb = drive.AvailableFreeSpace / 1024d / 1024d / 1024d;
            if (usedPercent >= 85 || freeGb < 25)
            {
                findings.Add(new AegisStorageIntelligenceFinding(
                    $"storage.drive-pressure.{drive.Name.TrimEnd('\\').Replace(':', '_')}",
                    AegisStorageFindingKind.CacheGrowthPattern,
                    drive.Name,
                    $"Drive used: {usedPercent:0.#}%, free: {freeGb:0.0} GB",
                    0,
                    usedPercent >= 92 ? "High" : "Medium",
                    false,
                    "Review cleanup previews, archive candidates, game libraries, and known-safe caches. Aegis will not delete user data automatically."));
            }
        }
    }

    private static void AddSignalBasedFindings(List<AegisStorageIntelligenceFinding> findings, IReadOnlyDictionary<string, double> signals)
    {
        var cacheGrowth = Value(signals, "CacheGrowthBytes");
        if (cacheGrowth > 0)
        {
            findings.Add(new AegisStorageIntelligenceFinding(
                "storage.cache-growth",
                AegisStorageFindingKind.CacheGrowthPattern,
                "Known safe cache categories",
                $"Cache growth estimate: {FormatBytes(cacheGrowth)}",
                (long)cacheGrowth,
                "Low",
                false,
                "Show exact categories in cleanup preview and require approval before clearing."));
        }

        var gameStorage = Value(signals, "GameStorageBytes");
        if (gameStorage > 0)
        {
            findings.Add(new AegisStorageIntelligenceFinding(
                "storage.game-usage",
                AegisStorageFindingKind.GameStorageUsage,
                "Game library locations",
                $"Game storage estimate: {FormatBytes(gameStorage)}",
                (long)gameStorage,
                "Low",
                false,
                "Show game storage usage only. Do not delete game folders or saved games."));
        }

        var duplicateBytes = Value(signals, "DuplicateCandidateBytes");
        if (duplicateBytes > 0)
        {
            findings.Add(new AegisStorageIntelligenceFinding(
                "storage.duplicate-candidates",
                AegisStorageFindingKind.DuplicateCandidate,
                "Duplicate candidate index",
                $"Duplicate candidate estimate: {FormatBytes(duplicateBytes)}",
                (long)duplicateBytes,
                "Medium",
                false,
                "Treat duplicates as review-only. User must inspect every file before removal."));
        }

        var ssdWear = Value(signals, "SsdWearPercent");
        if (ssdWear >= 80)
        {
            findings.Add(new AegisStorageIntelligenceFinding(
                "storage.ssd-wear",
                AegisStorageFindingKind.SsdWearIndicator,
                "SSD health indicators",
                $"SSD wear estimate: {ssdWear:0.#}%",
                0,
                "High",
                false,
                "Back up important data and run vendor storage diagnostics. Aegis will not attempt repair."));
        }

        findings.Add(new AegisStorageIntelligenceFinding(
            "storage.archive-candidates",
            AegisStorageFindingKind.ArchiveCandidate,
            "Large inactive files",
            "Archive detection is advisory until user-selected folders are explicitly added.",
            0,
            "Low",
            false,
            "Ask the user to choose folders before indexing archive candidates. Never scan documents broadly without consent."));
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }

    private static string FormatBytes(double bytes)
    {
        if (bytes >= 1024d * 1024d * 1024d) return $"{bytes / 1024d / 1024d / 1024d:0.0} GB";
        if (bytes >= 1024d * 1024d) return $"{bytes / 1024d / 1024d:0.0} MB";
        return $"{bytes:0} bytes";
    }
}
