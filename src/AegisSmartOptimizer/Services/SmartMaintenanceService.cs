using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class SmartMaintenanceService
{
    private readonly ScannerService _scannerService;
    private readonly HealthTimelineService _timelineService;
    private readonly SmartAlertService _alertService;
    private readonly AppDataStore _store;

    public SmartMaintenanceService(
        ScannerService scannerService,
        HealthTimelineService timelineService,
        SmartAlertService alertService,
        AppDataStore store)
    {
        _scannerService = scannerService;
        _timelineService = timelineService;
        _alertService = alertService;
        _store = store;
    }

    public async Task<(ScanReport Report, IReadOnlyList<MaintenanceInsight> Insights, IReadOnlyList<SmartAlert> Alerts)> RunAsync()
    {
        var settings = await _store.LoadSettingsAsync();
        if (!settings.SmartMaintenanceModeEnabled)
        {
            settings.SmartMaintenanceModeEnabled = true;
            await _store.SaveSettingsAsync(settings);
        }

        var report = await _scannerService.ScanAsync();
        await _timelineService.RecordScanAsync(report);
        var alerts = await _alertService.EvaluateAndStoreAsync(report);
        var insights = await BuildRecurringInsightsAsync(report);

        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = "Smart Maintenance scan",
            Category = "Maintenance",
            Details = $"{insights.Count} insight(s), {alerts.Count} open alert(s). No changes were forced.",
            HasRollback = false
        });

        return (report, insights, alerts);
    }

    private async Task<IReadOnlyList<MaintenanceInsight>> BuildRecurringInsightsAsync(ScanReport report)
    {
        var timeline = await _timelineService.LoadRecentAsync(14);
        var settings = await _store.LoadSettingsAsync();
        var insights = new List<MaintenanceInsight>();

        var lowStorageCount = timeline.Count(p => p.StorageFreeBytes is > 0 and < 20L * 1024 * 1024 * 1024);
        if (lowStorageCount >= 2)
        {
            insights.Add(new MaintenanceInsight
            {
                Area = "Storage",
                Finding = "Low disk space is recurring.",
                SuggestedFix = "Use Storage Cleanup report, then move large personal files manually if needed.",
                RecurrenceCount = lowStorageCount,
                RiskLevel = RiskLevel.Low
            });
        }

        var startupBloatCount = timeline.Count(p => p.StartupAppCount >= 12);
        if (startupBloatCount >= 2)
        {
            insights.Add(new MaintenanceInsight
            {
                Area = "Startup",
                Finding = "Startup app count is repeatedly high.",
                SuggestedFix = "Review startup entries and disable only recognized third-party launchers.",
                RecurrenceCount = startupBloatCount,
                RiskLevel = RiskLevel.Medium
            });
        }

        foreach (var ignored in settings.IgnoredProcesses.Take(8))
        {
            insights.Add(new MaintenanceInsight
            {
                Area = "Learned Ignore",
                Finding = $"{ignored} is ignored during process recommendations.",
                SuggestedFix = "Aegis will reduce noise for this known item unless you remove it from Settings.",
                RecurrenceCount = 1,
                RiskLevel = RiskLevel.Low,
                LearnedFromIgnoreList = true
            });
        }

        foreach (var recommendation in report.Recommendations.GroupBy(r => r.Category).Where(g => g.Count() > 1).Take(6))
        {
            insights.Add(new MaintenanceInsight
            {
                Area = recommendation.Key,
                Finding = $"Multiple related findings appeared in {recommendation.Key}.",
                SuggestedFix = "Review the highest-impact recommendation first.",
                RecurrenceCount = recommendation.Count(),
                RiskLevel = recommendation.Any(r => r.RiskLevel == RiskLevel.High) ? RiskLevel.High : RiskLevel.Medium
            });
        }

        return insights;
    }
}
