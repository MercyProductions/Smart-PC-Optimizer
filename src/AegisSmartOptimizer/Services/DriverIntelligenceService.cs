using System.Text.Json;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class DriverIntelligenceService
{
    private readonly ProcessRunner _runner;

    public DriverIntelligenceService(ProcessRunner runner)
    {
        _runner = runner;
    }

    public async Task<IReadOnlyList<DriverFinding>> AnalyzeAsync()
    {
        const string script = """
            Get-CimInstance Win32_PnPSignedDriver -ErrorAction SilentlyContinue |
              Where-Object { $_.DeviceName } |
              Select-Object -First 160 DeviceName,DriverVersion,DriverProviderName,DriverDate,IsSigned,InfName |
              ConvertTo-Json -Depth 3
            """;
        var result = await _runner.RunPowerShellAsync(script, 60000);
        var findings = new List<DriverFinding>();
        try
        {
            using var document = JsonDocument.Parse(result.Output);
            var elements = document.RootElement.ValueKind == JsonValueKind.Array
                ? document.RootElement.EnumerateArray().ToList()
                : new List<JsonElement> { document.RootElement };
            foreach (var driver in elements)
            {
                var name = Get(driver, "DeviceName");
                var provider = Get(driver, "DriverProviderName");
                var version = Get(driver, "DriverVersion");
                var signed = Get(driver, "IsSigned");
                var dateText = Get(driver, "DriverDate");
                var status = "Detected";
                var risk = "Normal";
                var guidance = "Monitor only. Use vendor or Windows Update for driver changes.";

                if (signed.Equals("False", StringComparison.OrdinalIgnoreCase))
                {
                    risk = "Unsigned";
                    guidance = "Unsigned driver detected. Verify vendor and consider replacing through official channels.";
                }
                else if (DateTime.TryParse(dateText, out var date) && date < DateTime.Now.AddYears(-5))
                {
                    risk = "Very outdated";
                    guidance = "Very old driver. Check OEM/vendor support page. Aegis will not auto-download drivers.";
                }

                findings.Add(new DriverFinding
                {
                    DeviceName = name,
                    DriverVersion = version,
                    Provider = provider,
                    Status = status,
                    Risk = risk,
                    Guidance = guidance
                });
            }
        }
        catch
        {
            // Driver inventory may be unavailable on restricted systems.
        }

        findings.AddRange(await ReadDriverCrashSignalsAsync());
        return findings
            .Where(f => !string.IsNullOrWhiteSpace(f.DeviceName))
            .OrderByDescending(f => f.Risk != "Normal")
            .ThenBy(f => f.DeviceName)
            .ToList();
    }

    private async Task<IEnumerable<DriverFinding>> ReadDriverCrashSignalsAsync()
    {
        const string script = """
            Get-WinEvent -FilterHashtable @{LogName='System'; StartTime=(Get-Date).AddDays(-14)} -ErrorAction SilentlyContinue |
              Where-Object { $_.ProviderName -match 'WHEA|Display|nvlddmkm|amdkmdag|disk|storahci|stornvme' -and $_.LevelDisplayName -match 'Error|Critical|Warning' } |
              Select-Object -First 20 ProviderName,Id,LevelDisplayName,Message | ConvertTo-Json -Depth 2
            """;
        var result = await _runner.RunPowerShellAsync(script, 60000);
        var findings = new List<DriverFinding>();
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(result.Output) ? "[]" : result.Output);
            var elements = document.RootElement.ValueKind == JsonValueKind.Array
                ? document.RootElement.EnumerateArray().ToList()
                : new List<JsonElement> { document.RootElement };
            foreach (var item in elements)
            {
                var provider = Get(item, "ProviderName");
                findings.Add(new DriverFinding
                {
                    DeviceName = provider,
                    Provider = provider,
                    Status = "Event Viewer signal",
                    Risk = "Crash-prone indicator",
                    Guidance = "Recent driver-related warning/error event. Review Event Viewer and vendor diagnostics before changing drivers."
                });
            }
        }
        catch
        {
            // Optional signal.
        }

        return findings;
    }

    private static string Get(JsonElement item, string property)
    {
        return item.TryGetProperty(property, out var value) ? value.ToString() : string.Empty;
    }
}
