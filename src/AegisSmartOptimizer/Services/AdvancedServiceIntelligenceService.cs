using System.Text.Json;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class AdvancedServiceIntelligenceService
{
    private readonly ServicesAnalyzer _servicesAnalyzer;
    private readonly ProcessRunner _runner;

    public AdvancedServiceIntelligenceService(ServicesAnalyzer servicesAnalyzer, ProcessRunner runner)
    {
        _servicesAnalyzer = servicesAnalyzer;
        _runner = runner;
    }

    public async Task<IReadOnlyList<ServiceIntelligenceItem>> AnalyzeAsync()
    {
        var services = await _servicesAnalyzer.AnalyzeAsync();
        var crashCounts = await ReadServiceCrashCountsAsync();
        return services.Select(service =>
        {
            var classification = Classify(service);
            crashCounts.TryGetValue(service.Name, out var crashes);
            var issue = crashes > 2
                ? $"Possible restart/crash loop ({crashes} Service Control Manager events)."
                : service.IsFailedOrStoppedAutoStart
                    ? "Auto-start service is not running."
                    : "No active issue detected.";

            return new ServiceIntelligenceItem
            {
                Name = service.Name,
                DisplayName = service.DisplayName,
                Classification = classification,
                State = service.State,
                StartMode = service.StartMode,
                Issue = issue,
                Recommendation = BuildRecommendation(classification, service, crashes),
                RiskLevel = service.IsMicrosoftService || classification is "Driver-related" or "Security" ? RiskLevel.High : RiskLevel.Medium
            };
        }).OrderByDescending(s => s.RiskLevel).ThenBy(s => s.DisplayName).ToList();
    }

    private async Task<Dictionary<string, int>> ReadServiceCrashCountsAsync()
    {
        const string script = """
            Get-WinEvent -FilterHashtable @{LogName='System'; ProviderName='Service Control Manager'; Id=7031,7034; StartTime=(Get-Date).AddDays(-7)} -ErrorAction SilentlyContinue |
              ForEach-Object {
                if ($_.Message -match 'The (?<svc>.+?) service') { $matches.svc }
              } | Group-Object | Select-Object Name,Count | ConvertTo-Json
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(result.Output) ? "[]" : result.Output);
            var items = document.RootElement.ValueKind == JsonValueKind.Array
                ? document.RootElement.EnumerateArray().ToList()
                : new List<JsonElement> { document.RootElement };
            foreach (var item in items)
            {
                var name = item.TryGetProperty("Name", out var n) ? n.ToString() : string.Empty;
                var count = item.TryGetProperty("Count", out var c) && c.TryGetInt32(out var value) ? value : 0;
                if (!string.IsNullOrWhiteSpace(name))
                {
                    map[name] = count;
                }
            }
        }
        catch
        {
            // Event parsing is optional.
        }

        return map;
    }

    private static string Classify(ServiceItem service)
    {
        var text = $"{service.Name} {service.DisplayName} {service.PathName}".ToLowerInvariant();
        if (service.IsMicrosoftService) return "Microsoft";
        if (text.Contains("driver") || text.Contains(".sys") || text.Contains("nvidia") || text.Contains("amd") || text.Contains("intel")) return "Driver-related";
        if (text.Contains("defender") || text.Contains("firewall") || text.Contains("vpn") || text.Contains("security") || text.Contains("anti")) return "Security";
        if (text.Contains("steam") || text.Contains("epic") || text.Contains("riot") || text.Contains("battle") || text.Contains("ea ")) return "Game launcher";
        return "Third-party";
    }

    private static string BuildRecommendation(string classification, ServiceItem service, int crashes)
    {
        if (classification == "Microsoft") return "Use Repair Tools or Event Viewer. Do not disable automatically.";
        if (classification == "Security") return "Confirm suite health before changing. Disabling security services can reduce protection.";
        if (classification == "Driver-related") return "Review driver health and vendor diagnostics. Do not disable unless instructed by vendor support.";
        if (crashes > 2) return "Review vendor logs and reinstall/repair the owning application if crashes persist.";
        if (service.IsFailedOrStoppedAutoStart) return "Consider Manual startup only after confirming the app is non-essential.";
        return "Monitor only.";
    }
}
