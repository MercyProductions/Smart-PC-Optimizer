using Aegis.Shared.Ecosystem;

namespace Aegis.Diagnostics.Hardware;

public sealed class AdvancedHardwareDiagnosticsEngine
{
    public IReadOnlyList<AegisHardwareDiagnosticFinding> Analyze(IReadOnlyDictionary<string, double> signals)
    {
        var findings = new List<AegisHardwareDiagnosticFinding>();
        AddThreshold(findings, signals, "SmartReallocatedSectors", 1, "SMART analysis", "Storage reallocation count is non-zero.", "Back up data and run vendor storage diagnostics.", 25);
        AddThreshold(findings, signals, "CpuTemperatureCelsius", 90, "Thermal analysis", "CPU temperature is in possible throttling range.", "Inspect cooling, dust, fan curves, and background load.", 18);
        AddThreshold(findings, signals, "GpuTemperatureCelsius", 87, "GPU stability diagnostics", "GPU temperature is high during sampled workload.", "Check airflow, overlays, driver stability, and power target.", 16);
        AddThreshold(findings, signals, "BatteryWearPercent", 25, "Battery wear analysis", "Battery wear appears elevated.", "Review battery report and adjust charging profile if available.", 12);
        AddThreshold(findings, signals, "FanRpmMissing", 1, "Fan monitoring", "Fan telemetry is unavailable from firmware.", "Use OEM diagnostics if thermal symptoms persist.", 4);
        AddThreshold(findings, signals, "MemoryErrorSignals", 1, "Memory stress diagnostics", "Memory error signals were detected.", "Run Windows Memory Diagnostic or vendor memory stress tools.", 20);
        AddThreshold(findings, signals, "PowerThrottleSignals", 1, "Power usage analysis", "Power throttling signals are present.", "Review power mode, adapter wattage, BIOS, and thermal headroom.", 14);

        if (findings.Count == 0)
        {
            findings.Add(new AegisHardwareDiagnosticFinding("Hardware diagnostics", "Healthy", "No supplied hardware signals crossed advisory thresholds.", "Continue periodic monitoring.", 0));
        }

        return findings.OrderByDescending(f => f.SeverityScore).ToList();
    }

    public IReadOnlyList<string> BuildSafeDiagnosticCommands()
    {
        return
        [
            "Get-PhysicalDisk | Select FriendlyName, HealthStatus, OperationalStatus",
            "Get-CimInstance Win32_Battery | Select EstimatedChargeRemaining, BatteryStatus",
            "Get-CimInstance Win32_Fan",
            "Get-WinEvent -LogName System -MaxEvents 200 | Where ProviderName -match 'WHEA|disk|Display'"
        ];
    }

    private static void AddThreshold(List<AegisHardwareDiagnosticFinding> findings, IReadOnlyDictionary<string, double> signals, string key, double threshold, string area, string status, string guidance, int severity)
    {
        if (!signals.TryGetValue(key, out var value) || value < threshold)
        {
            return;
        }

        findings.Add(new AegisHardwareDiagnosticFinding(area, status, $"{key}: {value:0.##}", guidance, severity));
    }
}
