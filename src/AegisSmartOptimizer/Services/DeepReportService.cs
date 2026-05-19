using System.IO;
using System.Text;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Services;

public sealed class DeepReportService
{
    private readonly AppDataStore _store;
    private readonly ScannerService _scannerService;
    private readonly TroubleshooterIntegrationService _readinessService;

    public DeepReportService(AppDataStore store, ScannerService scannerService, TroubleshooterIntegrationService readinessService)
    {
        _store = store;
        _scannerService = scannerService;
        _readinessService = readinessService;
    }

    public IReadOnlyList<DeepReportDescriptor> GetDescriptors()
    {
        return
        [
            new DeepReportDescriptor { Name = "Full system health report", Description = "Health score, all findings, warnings, diagnostics, and trend context." },
            new DeepReportDescriptor { Name = "Gaming readiness report", Description = "Launch blockers, anti-cheat risks, runtimes, and performance profile suggestions." },
            new DeepReportDescriptor { Name = "Startup performance report", Description = "Startup app count, impact ranking, and reversible disable recommendations." },
            new DeepReportDescriptor { Name = "Storage cleanup report", Description = "Safe cleanup categories, protected-folder policy, skipped items, and growth signal." },
            new DeepReportDescriptor { Name = "Security posture report", Description = "Defender/firewall/update status, conflicts, and safe repair shortcuts." }
        ];
    }

    public async Task<string> GenerateAsync(string reportName)
    {
        var scan = await _scannerService.ScanAsync();
        var readiness = await _readinessService.BuildAndShareAsync(scan);
        var builder = new StringBuilder();
        builder.AppendLine($"Aegis Deep Report: {reportName}");
        builder.AppendLine($"Created: {DateTimeOffset.Now:g}");
        builder.AppendLine($"Health score: {scan.Snapshot.HealthScore}");
        builder.AppendLine($"System readiness: {readiness.Score}");
        builder.AppendLine();

        switch (reportName)
        {
            case "Gaming readiness report":
                AppendReadiness(builder, readiness);
                AppendRecommendations(builder, scan.Recommendations.Where(r => r.Category is "Processes" or "Startup" or "Storage"));
                break;
            case "Startup performance report":
                builder.AppendLine($"Startup entries: {scan.StartupItems.Count}");
                foreach (var item in scan.StartupItems.Take(40))
                {
                    builder.AppendLine($"- {item.Name}: {item.EstimatedImpact}, {item.Source}, {item.Recommendation}");
                }
                break;
            case "Storage cleanup report":
                builder.AppendLine($"Recoverable estimate: {Formatters.FormatBytes(scan.Snapshot.EstimatedRecoverableBytes)}");
                foreach (var target in scan.CleanupTargets)
                {
                    builder.AppendLine($"- {target.Category}: {target.SizeDisplay}, {target.FileCount} file(s), risk {target.RiskLevel}");
                }
                break;
            case "Security posture report":
                builder.AppendLine(scan.Snapshot.SecurityStatus);
                builder.AppendLine(scan.Snapshot.WindowsUpdateStatus);
                AppendList(builder, "Security conflicts", readiness.SecurityConflicts);
                break;
            default:
                builder.AppendLine($"Storage free: {Formatters.FormatBytes(scan.Snapshot.SystemDriveFreeBytes)}");
                builder.AppendLine($"Boot estimate: {scan.Snapshot.BootTimeEstimate}");
                builder.AppendLine($"Failed services: {scan.Snapshot.FailedServiceCount}");
                builder.AppendLine($"Critical events: {scan.Snapshot.CriticalEventCount}");
                AppendRecommendations(builder, scan.Recommendations);
                AppendReadiness(builder, readiness);
                break;
        }

        var file = Path.Combine(_store.ReportPath, $"{Sanitize(reportName)}-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.txt");
        await File.WriteAllTextAsync(file, builder.ToString(), Encoding.UTF8);
        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = $"Generated {reportName}",
            Category = "Deep Reports",
            Details = file,
            HasRollback = false
        });
        return file;
    }

    private static void AppendReadiness(StringBuilder builder, SystemReadinessReport readiness)
    {
        builder.AppendLine();
        builder.AppendLine("System Readiness");
        builder.AppendLine($"Score: {readiness.Score}");
        builder.AppendLine(readiness.Summary);
        AppendList(builder, "Launch blockers", readiness.LaunchBlockers);
        AppendList(builder, "Missing runtimes", readiness.MissingRuntimes);
        AppendList(builder, "Security conflicts", readiness.SecurityConflicts);
        AppendList(builder, "Anti-cheat/game risks", readiness.AntiCheatAndGameRisks);
    }

    private static void AppendRecommendations(StringBuilder builder, IEnumerable<Recommendation> recommendations)
    {
        builder.AppendLine();
        builder.AppendLine("Recommendations");
        foreach (var recommendation in recommendations)
        {
            builder.AppendLine($"- [{recommendation.Severity}] {recommendation.Category}: {recommendation.Problem}");
            builder.AppendLine($"  Why: {recommendation.WhyItMatters}");
            builder.AppendLine($"  Fix: {recommendation.SuggestedFix}");
        }
    }

    private static void AppendList(StringBuilder builder, string title, IReadOnlyCollection<string> values)
    {
        builder.AppendLine();
        builder.AppendLine(title);
        if (values.Count == 0)
        {
            builder.AppendLine("- None");
            return;
        }

        foreach (var value in values)
        {
            builder.AppendLine($"- {value}");
        }
    }

    private static string Sanitize(string value)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(c, '-');
        }

        return value.Replace(' ', '-').ToLowerInvariant();
    }
}
