using System.Text.RegularExpressions;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class PowerPlanService
{
    private readonly ProcessRunner _runner;
    private readonly AppDataStore _store;
    private readonly LoggingService _logger;

    public PowerPlanService(ProcessRunner runner, AppDataStore store, LoggingService logger)
    {
        _runner = runner;
        _store = store;
        _logger = logger;
    }

    public async Task<string> GetActivePlanAsync()
    {
        var result = await _runner.RunAsync("powercfg.exe", "/getactivescheme");
        return string.IsNullOrWhiteSpace(result.Output) ? "Unknown" : result.Output.Trim();
    }

    public async Task<string> EnableGamingModeAsync(bool dryRun = false)
    {
        var active = await GetActivePlanAsync();
        var activeGuid = ExtractGuid(active);
        var plans = await GetPlansAsync();
        var target = plans.FirstOrDefault(p => p.Name.Contains("Ultimate Performance", StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(target.Guid))
        {
            target = plans.FirstOrDefault(p => p.Name.Contains("High performance", StringComparison.OrdinalIgnoreCase));
        }

        if (string.IsNullOrWhiteSpace(target.Guid))
        {
            return "No High Performance or Ultimate Performance power plan was found. Gaming Mode can still pause Aegis background work.";
        }

        if (dryRun)
        {
            return $"Dry run: would switch from {active} to {target.Name}. No power plan was changed.";
        }

        var result = await _runner.RunAsync("powercfg.exe", $"/setactive {target.Guid}");
        if (result.ExitCode == 0 && !string.IsNullOrWhiteSpace(activeGuid))
        {
            await _store.AddRollbackRecordAsync(new RollbackRecord
            {
                ActionKind = RollbackActionKind.PowerPlanRestore,
                Name = "Previous power plan",
                OriginalLocation = activeGuid,
                Payload = active,
                Applied = false
            });

            await _store.AddHistoryAsync(new HistoryRecord
            {
                Action = "Gaming Mode enabled",
                Category = "Gaming Mode",
                Details = $"Power plan changed from {active} to {target.Name}.",
                HasRollback = true
            });
        }

        await _logger.InfoAsync($"Gaming mode power plan switch: {result.ExitCode} {result.Output}");
        return result.ExitCode == 0 ? $"Gaming Mode enabled using {target.Name}." : result.Output;
    }

    public async Task<string> RestorePreviousPowerPlanAsync()
    {
        var records = await _store.LoadRollbackRecordsAsync();
        var record = records.FirstOrDefault(r => !r.Applied && r.ActionKind == RollbackActionKind.PowerPlanRestore);
        if (record is null)
        {
            return "No previous power plan rollback record was found.";
        }

        var result = await _runner.RunAsync("powercfg.exe", $"/setactive {record.OriginalLocation}");
        if (result.ExitCode == 0)
        {
            record.Applied = true;
            await _store.UpdateRollbackRecordsAsync(records);
            await _store.AddHistoryAsync(new HistoryRecord
            {
                Action = "Gaming Mode reverted",
                Category = "Gaming Mode",
                Details = record.Payload,
                HasRollback = false
            });
        }

        return result.ExitCode == 0 ? "Previous power plan restored." : result.Output;
    }

    public async Task<List<(string Guid, string Name)>> GetPlansAsync()
    {
        var result = await _runner.RunAsync("powercfg.exe", "/list");
        var plans = new List<(string Guid, string Name)>();
        foreach (Match match in Regex.Matches(result.Output, @"Power Scheme GUID:\s*(?<guid>[a-f0-9-]+)\s*\((?<name>[^)]+)\)", RegexOptions.IgnoreCase))
        {
            plans.Add((match.Groups["guid"].Value, match.Groups["name"].Value));
        }

        return plans;
    }

    private static string? ExtractGuid(string value)
    {
        var match = Regex.Match(value, @"[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}", RegexOptions.IgnoreCase);
        return match.Success ? match.Value : null;
    }
}
