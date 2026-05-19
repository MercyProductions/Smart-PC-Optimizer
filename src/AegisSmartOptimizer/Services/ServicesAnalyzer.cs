using System.Text.Json;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class ServicesAnalyzer
{
    private readonly ProcessRunner _runner;
    private readonly LoggingService _logger;

    public ServicesAnalyzer(ProcessRunner runner, LoggingService logger)
    {
        _runner = runner;
        _logger = logger;
    }

    public async Task<List<ServiceItem>> AnalyzeAsync()
    {
        const string script = """
            Get-CimInstance Win32_Service |
              Select-Object Name,DisplayName,State,StartMode,PathName |
              ConvertTo-Json -Depth 3
            """;

        var result = await _runner.RunPowerShellAsync(script, 90000);
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.Output))
        {
            await _logger.WarnAsync($"Service analysis failed: {result.Output}");
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(result.Output);
            var elements = document.RootElement.ValueKind == JsonValueKind.Array
                ? document.RootElement.EnumerateArray().ToList()
                : [document.RootElement];

            return elements
                .Select(CreateServiceItem)
                .Where(s => s.IsFailedOrStoppedAutoStart || !s.IsMicrosoftService)
                .OrderByDescending(s => s.RiskLevel)
                .ThenBy(s => s.DisplayName)
                .Take(150)
                .ToList();
        }
        catch (Exception ex)
        {
            await _logger.ErrorAsync("Could not parse service analysis output.", ex);
            return [];
        }
    }

    private static ServiceItem CreateServiceItem(JsonElement element)
    {
        var name = GetJsonString(element, "Name");
        var display = GetJsonString(element, "DisplayName");
        var state = GetJsonString(element, "State");
        var startMode = GetJsonString(element, "StartMode");
        var path = GetJsonString(element, "PathName");
        var isMicrosoft = IsMicrosoftService(path, display);
        var stoppedAuto = startMode.Equals("Auto", StringComparison.OrdinalIgnoreCase)
                          && !state.Equals("Running", StringComparison.OrdinalIgnoreCase);

        return new ServiceItem
        {
            Name = name,
            DisplayName = string.IsNullOrWhiteSpace(display) ? name : display,
            State = state,
            StartMode = startMode,
            PathName = path,
            IsMicrosoftService = isMicrosoft,
            IsFailedOrStoppedAutoStart = stoppedAuto,
            RiskLevel = stoppedAuto ? RiskLevel.Medium : RiskLevel.Low,
            Recommendation = isMicrosoft
                ? "Microsoft service. Recommend repair/investigation only, not disabling."
                : stoppedAuto
                    ? "Auto-start third-party service is not running. Check vendor health or set to manual after confirmation."
                    : "Third-party service. Review only if it affects boot or resource usage."
        };
    }

    private static bool IsMicrosoftService(string path, string displayName)
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        return path.StartsWith(windows, StringComparison.OrdinalIgnoreCase)
               || path.Contains(@"\Microsoft\", StringComparison.OrdinalIgnoreCase)
               || displayName.Contains("Microsoft", StringComparison.OrdinalIgnoreCase)
               || displayName.Contains("Windows", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetJsonString(JsonElement element, string property)
    {
        return element.TryGetProperty(property, out var value) ? value.ToString() : string.Empty;
    }
}
