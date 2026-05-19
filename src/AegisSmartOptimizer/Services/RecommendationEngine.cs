using System.IO;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class RecommendationEngine
{
    public List<Recommendation> BuildRecommendations(
        IEnumerable<CleanupTarget> cleanupTargets,
        IEnumerable<StartupItem> startupItems,
        IEnumerable<ProcessItem> processItems,
        IEnumerable<ServiceItem> serviceItems,
        string updateStatus,
        string securityStatus,
        long freeSystemDriveBytes)
    {
        var recommendations = new List<Recommendation>();
        var cleanupBytes = cleanupTargets.Where(c => !c.RequiresExplicitConsent).Sum(c => c.EstimatedBytes);
        if (cleanupBytes > 500L * 1024 * 1024)
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Suggested,
                Category = "Cleanup",
                Problem = "Safe cleanup can recover meaningful disk space.",
                WhyItMatters = "Low free space can slow Windows updates, indexing, and app installs.",
                SuggestedFix = "Review selected cleanup categories and run Safe Cleanup.",
                RiskLevel = RiskLevel.Low,
                Reversible = false,
                ConfirmationRequired = true,
                ImpactScore = 65
            });
        }

        if (freeSystemDriveBytes is > 0 and < 20L * 1024 * 1024 * 1024)
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Warning,
                Category = "Storage",
                Problem = "System drive free space is low.",
                WhyItMatters = "Windows needs free space for updates, paging, hibernation, and crash recovery.",
                SuggestedFix = "Run safe cleanup, move large personal files manually, or uninstall unused apps through Windows Settings.",
                RiskLevel = RiskLevel.Low,
                Reversible = true,
                ConfirmationRequired = true,
                ImpactScore = 80
            });
        }

        foreach (var item in startupItems.Where(s => s.EstimatedImpact is "High" or "Medium" && !s.Recommendation.Contains("Microsoft", StringComparison.OrdinalIgnoreCase)).Take(6))
        {
            recommendations.Add(new Recommendation
            {
                Severity = item.EstimatedImpact == "High" ? RecommendationSeverity.Warning : RecommendationSeverity.Suggested,
                Category = "Startup",
                Problem = $"{item.Name} may slow sign-in.",
                WhyItMatters = "Startup apps compete for CPU, disk, and network immediately after logon.",
                SuggestedFix = "Disable the startup entry instead of deleting it. Aegis creates rollback records.",
                RiskLevel = item.RiskLevel,
                Reversible = true,
                ConfirmationRequired = true,
                ImpactScore = item.EstimatedImpact == "High" ? 75 : 55
            });
        }

        foreach (var process in processItems.Where(p => !p.IsSystemCritical && p.CpuPercent > 20).Take(5))
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Warning,
                Category = "Processes",
                Problem = $"{process.Name} is using high CPU.",
                WhyItMatters = "Sustained CPU load can reduce battery life, increase heat, and make games/apps stutter.",
                SuggestedFix = "Inspect the process path and end only if you recognize it and saved your work.",
                RiskLevel = RiskLevel.Medium,
                Reversible = false,
                ConfirmationRequired = true,
                ImpactScore = 70
            });
        }

        foreach (var service in serviceItems.Where(s => s.IsFailedOrStoppedAutoStart).Take(6))
        {
            recommendations.Add(new Recommendation
            {
                Severity = service.IsMicrosoftService ? RecommendationSeverity.Warning : RecommendationSeverity.Suggested,
                Category = "Services",
                Problem = $"{service.DisplayName} is configured for auto-start but is not running.",
                WhyItMatters = "Repeated service failures can indicate broken drivers, update issues, or vendor software problems.",
                SuggestedFix = service.IsMicrosoftService ? "Use Repair Tools or Event Viewer context instead of disabling." : "Review vendor service settings before changing startup mode.",
                RiskLevel = RiskLevel.Medium,
                Reversible = true,
                ConfirmationRequired = true,
                ImpactScore = service.IsMicrosoftService ? 68 : 50
            });
        }

        if (securityStatus.Contains("disabled", StringComparison.OrdinalIgnoreCase)
            || securityStatus.Contains("not running", StringComparison.OrdinalIgnoreCase))
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Critical,
                Category = "Security",
                Problem = "Windows security protection appears disabled or not running.",
                WhyItMatters = "Firewall and malware protection are baseline safeguards for a Windows PC.",
                SuggestedFix = "Open Windows Security or Services and re-enable protection after confirming no third-party suite is replacing it.",
                RiskLevel = RiskLevel.Low,
                Reversible = true,
                ConfirmationRequired = true,
                ImpactScore = 95
            });
        }

        if (updateStatus.Contains("old", StringComparison.OrdinalIgnoreCase)
            || updateStatus.Contains("not checked", StringComparison.OrdinalIgnoreCase))
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Warning,
                Category = "Windows Update",
                Problem = "Windows update status needs attention.",
                WhyItMatters = "Missing updates can affect stability, drivers, and security fixes.",
                SuggestedFix = "Open Windows Update and check for updates. Use the repair tool only if updates are stuck.",
                RiskLevel = RiskLevel.Low,
                Reversible = true,
                ConfirmationRequired = true,
                ImpactScore = 72
            });
        }

        if (recommendations.Count == 0)
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Optional,
                Category = "System",
                Problem = "No urgent optimization issues found.",
                WhyItMatters = "A clean scan means the best move is to avoid unnecessary tweaks.",
                SuggestedFix = "Keep monitoring. Use optional cleanup only when you want to recover space.",
                RiskLevel = RiskLevel.Low,
                Reversible = true,
                ConfirmationRequired = false,
                ImpactScore = 0
            });
        }

        return recommendations
            .OrderByDescending(r => r.Severity == RecommendationSeverity.Critical)
            .ThenByDescending(r => r.ImpactScore)
            .ThenBy(r => r.Category)
            .ToList();
    }

    public int CalculateHealthScore(IEnumerable<Recommendation> recommendations)
    {
        var score = 100;
        foreach (var recommendation in recommendations)
        {
            score -= recommendation.Severity switch
            {
                RecommendationSeverity.Critical => 22,
                RecommendationSeverity.Warning => 10,
                RecommendationSeverity.Suggested => 5,
                RecommendationSeverity.Optional => 0,
                _ => 0
            };
        }

        return Math.Clamp(score, 0, 100);
    }

    public string GetStorageStatus(DriveInfo? drive)
    {
        if (drive is null || !drive.IsReady)
        {
            return "Unknown";
        }

        var freePercent = drive.TotalSize == 0 ? 0 : (double)drive.AvailableFreeSpace / drive.TotalSize * 100;
        return freePercent switch
        {
            < 10 => "Critical",
            < 20 => "Low",
            _ => "Healthy"
        };
    }
}
