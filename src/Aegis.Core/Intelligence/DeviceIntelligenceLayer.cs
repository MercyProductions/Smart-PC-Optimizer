using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Intelligence;

public sealed class DeviceIntelligenceLayer
{
    public AegisUnifiedHealthReport Correlate(IEnumerable<AegisTelemetryRecord> telemetry, IEnumerable<AegisModuleRuntimeState> moduleStates)
    {
        var records = telemetry.ToList();
        var signals = new List<AegisHealthSignal>();

        AddThresholdSignal(signals, records, "StartupAppCount", 18, "Startup problems", "High startup item count can slow sign-in and increase idle load.", "Review startup entries and delay or disable nonessential apps.");
        AddThresholdSignal(signals, records, "DriverWarningCount", 1, "Driver instability", "Driver warnings can indicate hardware or vendor software instability.", "Use driver guidance and vendor diagnostics. Do not auto-download drivers.");
        AddThresholdSignal(signals, records, "DiskHealthWarnings", 1, "Storage deterioration", "Storage warnings can precede data loss or severe performance drops.", "Back up important data and run SMART/storage diagnostics.");
        AddThresholdSignal(signals, records, "OverlayConflictCount", 2, "Gaming instability", "Multiple overlays can interfere with frame pacing, anti-cheat, or capture.", "Use Gaming Readiness Scan before clean launch.");
        AddThresholdSignal(signals, records, "CriticalServiceCrashes", 3, "Service failures", "Repeated service crashes can break updates, security, networking, or app launch.", "Run Stability Scan and guided repair workflows.");
        AddThresholdSignal(signals, records, "NetworkErrorCount", 1, "Network instability", "Network errors can affect updates, cloud saves, games, and remote support.", "Run Network Tools handoff and DNS/adapter diagnostics.");
        AddThresholdSignal(signals, records, "RamUsagePercent", 85, "Memory pressure", "High RAM use should be tied to process ownership before closing apps.", "Run memory workflow and compare against performance baseline.");
        AddThresholdSignal(signals, records, "DiskUsagePercent", 90, "Disk saturation", "Sustained disk saturation can slow startup and foreground apps.", "Review startup and background process correlation before cleanup.");
        AddThresholdSignal(signals, records, "FailedUpdateCount", 1, "Update reliability", "Failed updates can leave security patches and runtime fixes unavailable.", "Run Windows Update service repair workflow.");
        AddThresholdSignal(signals, records, "BsodCount", 1, "Stability risk", "Blue-screen indicators require driver and hardware correlation.", "Use Driver Intelligence and vendor diagnostics; do not auto-download drivers.");

        foreach (var state in moduleStates.Where(s => s.State is AegisModuleState.Error or AegisModuleState.NeedsUpdate))
        {
            signals.Add(new AegisHealthSignal("Module state", $"{state.ModuleId}: {state.State}", 8, state.Status, "Open Launcher and update or repair the module.", false));
        }

        var score = Math.Clamp(100 - signals.Sum(s => s.ScoreImpact), 0, 100);
        var recommendations = signals.Select(s => s.Recommendation).Distinct().ToList();
        var predictive = signals.Where(s => s.Predictive).Select(s => s.Summary).Distinct().ToList();
        return new AegisUnifiedHealthReport(DateTimeOffset.Now, score, signals, recommendations, predictive);
    }

    private static void AddThresholdSignal(List<AegisHealthSignal> signals, IReadOnlyList<AegisTelemetryRecord> records, string metric, double threshold, string area, string summary, string recommendation)
    {
        var latest = records.FirstOrDefault(r => r.Metric.Equals(metric, StringComparison.OrdinalIgnoreCase));
        if (latest is null || latest.Value < threshold)
        {
            return;
        }

        signals.Add(new AegisHealthSignal(area, summary, latest.Value >= threshold * 2 ? 18 : 10, $"{metric}: {latest.Value:0.##}", recommendation, true));
    }
}
