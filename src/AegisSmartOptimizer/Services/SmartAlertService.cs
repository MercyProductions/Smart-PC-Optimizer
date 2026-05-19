using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class SmartAlertService
{
    private readonly AppDataStore _store;

    public SmartAlertService(AppDataStore store)
    {
        _store = store;
    }

    public async Task<IReadOnlyList<SmartAlert>> EvaluateAndStoreAsync(ScanReport report)
    {
        var alerts = await _store.LoadAlertsAsync();
        foreach (var alert in BuildAlerts(report))
        {
            if (!alerts.Any(existing =>
                    !existing.IsAcknowledged &&
                    existing.Category.Equals(alert.Category, StringComparison.OrdinalIgnoreCase) &&
                    existing.Title.Equals(alert.Title, StringComparison.OrdinalIgnoreCase)))
            {
                alerts.Insert(0, alert);
            }
        }

        await _store.SaveAlertsAsync(alerts);
        return alerts.Where(a => !a.IsAcknowledged).ToList();
    }

    public async Task<IReadOnlyList<SmartAlert>> LoadOpenAlertsAsync()
    {
        return (await _store.LoadAlertsAsync())
            .Where(a => !a.IsAcknowledged)
            .OrderByDescending(a => a.Severity)
            .ThenByDescending(a => a.CreatedAt)
            .ToList();
    }

    public async Task AcknowledgeAsync(SmartAlert alert)
    {
        var alerts = await _store.LoadAlertsAsync();
        var stored = alerts.FirstOrDefault(a => a.Id == alert.Id);
        if (stored is not null)
        {
            stored.IsAcknowledged = true;
            await _store.SaveAlertsAsync(alerts);
        }
    }

    private static IEnumerable<SmartAlert> BuildAlerts(ScanReport report)
    {
        var snapshot = report.Snapshot;
        if (snapshot.SystemDriveFreeBytes is > 0 and < 20L * 1024 * 1024 * 1024)
        {
            yield return Alert(RecommendationSeverity.Warning, "Storage", "Low disk space",
                $"{Utilities.Formatters.FormatBytes(snapshot.SystemDriveFreeBytes)} free on the system drive.",
                "Review Storage Cleanup report and run approved safe cleanup.");
        }

        if (snapshot.StartupAppCount >= 12)
        {
            yield return Alert(RecommendationSeverity.Warning, "Startup", "Startup bloat increasing",
                $"{snapshot.StartupAppCount} startup entries detected.",
                "Review Startup Manager and disable only entries you recognize.");
        }

        if (!snapshot.SecurityStatus.Contains("Running", StringComparison.OrdinalIgnoreCase))
        {
            yield return Alert(RecommendationSeverity.Critical, "Security", "Defender or Firewall needs attention",
                snapshot.SecurityStatus,
                "Open Diagnostics or Windows Security before optimization.");
        }

        if (snapshot.WindowsUpdateStatus.Contains("old", StringComparison.OrdinalIgnoreCase))
        {
            yield return Alert(RecommendationSeverity.Warning, "Windows Update", "Windows updates may be stale",
                snapshot.WindowsUpdateStatus,
                "Check Windows Update or use the safe update cache repair if updates are stuck.");
        }

        if (snapshot.CriticalEventCount > 0)
        {
            yield return Alert(RecommendationSeverity.Warning, "Stability", "Critical events detected",
                $"{snapshot.CriticalEventCount} critical System event(s) in the last 7 days.",
                "Open Diagnostics and review Event Viewer details.");
        }

        if (snapshot.CpuUsagePercent > 30 || snapshot.MemoryUsagePercent > 85)
        {
            yield return Alert(RecommendationSeverity.Suggested, "Idle Load", "High idle resource pressure",
                $"CPU {snapshot.CpuUsagePercent:0.#}%, RAM {snapshot.MemoryUsagePercent:0.#}%.",
                "Review Processes and add known noisy apps to the ignore list if expected.");
        }
    }

    private static SmartAlert Alert(RecommendationSeverity severity, string category, string title, string details, string action)
    {
        return new SmartAlert
        {
            Severity = severity,
            Category = category,
            Title = title,
            Details = details,
            SuggestedAction = action
        };
    }
}
