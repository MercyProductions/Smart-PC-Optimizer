using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class PredictiveHealthService
{
    private readonly AppDataStore _store;

    public PredictiveHealthService(AppDataStore store)
    {
        _store = store;
    }

    public async Task<IReadOnlyList<PredictiveHealthFinding>> AnalyzeAsync()
    {
        var timeline = await _store.LoadHealthTimelineAsync();
        var telemetry = await _store.LoadTelemetryHistoryAsync();
        var findings = new List<PredictiveHealthFinding>();

        var recent = timeline.Take(14).ToList();
        if (recent.Count >= 3)
        {
            var startupTrend = recent.First().StartupAppCount - recent.Last().StartupAppCount;
            if (startupTrend >= 3)
            {
                findings.Add(Finding(RecommendationSeverity.Warning, "Startup slowdown trend",
                    $"Startup entry count increased by {startupTrend} in recent history.",
                    "Boot times may drift upward as more launchers/services start at sign-in.",
                    "Run Startup Performance report and disable only recognized third-party entries.",
                    78));
            }

            var freeDrop = recent.Last().StorageFreeBytes - recent.First().StorageFreeBytes;
            if (freeDrop > 5L * 1024 * 1024 * 1024)
            {
                findings.Add(Finding(RecommendationSeverity.Suggested, "Storage growth trend",
                    $"System drive free space dropped by {Utilities.Formatters.FormatBytes(freeDrop)}.",
                    "Fast storage growth can break updates or increase paging pressure.",
                    "Review Storage Cleanup report and inspect large apps manually.",
                    70));
            }
        }

        var telemetryRecent = telemetry.Take(30).ToList();
        if (telemetryRecent.Count >= 5)
        {
            var highRam = telemetryRecent.Count(t => t.RamUsagePercent > 85);
            if (highRam >= 3)
            {
                findings.Add(Finding(RecommendationSeverity.Warning, "RAM pressure trend",
                    $"{highRam} recent telemetry samples show RAM above 85%.",
                    "Sustained RAM pressure can cause paging, stutter, and slow app switching.",
                    "Review high-memory processes and add known expected tools to ignore list.",
                    82));
            }

            var thermal = telemetryRecent.Where(t => t.CpuTemperatureCelsius is > 90 || t.GpuTemperatureCelsius is > 88).ToList();
            if (thermal.Count > 0)
            {
                findings.Add(Finding(RecommendationSeverity.Warning, "Thermal throttling risk",
                    $"{thermal.Count} sample(s) show high CPU/GPU temperature.",
                    "Thermal throttling can reduce performance and indicate cooling issues.",
                    "Check airflow, dust, fan curves, and background load before long gaming sessions.",
                    68));
            }

            var diskWarnings = telemetryRecent.Sum(t => t.DiskHealthWarningCount);
            if (diskWarnings > 0)
            {
                findings.Add(Finding(RecommendationSeverity.Critical, "Disk deterioration indicators",
                    $"{diskWarnings} disk-related warning/error signal(s) observed recently.",
                    "Disk warnings can precede data loss or Windows instability.",
                    "Back up important data and review manufacturer SMART tools. Aegis will not auto-repair disks.",
                    88));
            }
        }

        var criticalEvents = recent.Sum(t => t.CriticalEventCount);
        if (criticalEvents > 0)
        {
            findings.Add(Finding(RecommendationSeverity.Warning, "Crash/BSOD indicator trend",
                $"{criticalEvents} critical System event(s) appear in recent scan history.",
                "Repeated critical events may indicate drivers, storage, power, or update problems.",
                "Run Diagnostics and Deep Health report before applying optimizations.",
                74));
        }

        if (findings.Count == 0)
        {
            findings.Add(Finding(RecommendationSeverity.Optional, "Stable trend",
                "No strong predictive risk pattern is available yet.",
                "Aegis needs more timeline and telemetry samples to predict confidently.",
                "Keep Smart Maintenance enabled and review alerts weekly.",
                45));
        }

        return findings.OrderByDescending(f => f.Severity).ThenByDescending(f => f.Confidence).ToList();
    }

    private static PredictiveHealthFinding Finding(RecommendationSeverity severity, string signal, string trend, string risk, string action, int confidence)
    {
        return new PredictiveHealthFinding
        {
            Severity = severity,
            Signal = signal,
            Trend = trend,
            RiskAssessment = risk,
            PreventativeAction = action,
            Confidence = confidence
        };
    }
}
