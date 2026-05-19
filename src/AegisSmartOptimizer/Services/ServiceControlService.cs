using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class ServiceControlService
{
    private readonly ProcessRunner _runner;
    private readonly AppDataStore _store;
    private readonly RestorePointService _restorePointService;
    private readonly LoggingService _logger;

    public ServiceControlService(ProcessRunner runner, AppDataStore store, RestorePointService restorePointService, LoggingService logger)
    {
        _runner = runner;
        _store = store;
        _restorePointService = restorePointService;
        _logger = logger;
    }

    public async Task<string> SetStartupModeAsync(ServiceItem service, string targetMode, bool createRestorePoint, bool dryRun = false)
    {
        if (service.IsMicrosoftService)
        {
            return "Aegis blocks automatic Microsoft service startup changes.";
        }

        if (!IsSupportedMode(targetMode))
        {
            return "Unsupported service startup mode.";
        }

        if (dryRun)
        {
            return $"Dry run: would change service '{service.DisplayName}' from {service.StartMode} to {targetMode}. No service was changed.";
        }

        if (createRestorePoint)
        {
            await _restorePointService.CreateRestorePointAsync($"Service startup mode change {service.Name}");
        }

        var result = await _runner.RunAsync("sc.exe", $"config \"{service.Name}\" start= {ToScMode(targetMode)}");
        if (result.ExitCode != 0)
        {
            return $"Could not change service startup mode: {result.Output}";
        }

        await _store.AddRollbackRecordAsync(new RollbackRecord
        {
            ActionKind = RollbackActionKind.ServiceStartupRestore,
            Name = service.DisplayName,
            OriginalLocation = service.Name,
            Payload = service.StartMode,
            Applied = false
        });

        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = $"Changed service startup mode: {service.DisplayName}",
            Category = "Services",
            Details = $"{service.Name}: {service.StartMode} -> {targetMode}",
            HasRollback = true
        });

        await _logger.InfoAsync($"Service {service.Name} startup mode changed from {service.StartMode} to {targetMode}.");
        return $"Service startup mode changed to {targetMode}. Rollback is available in Restore History.";
    }

    private static bool IsSupportedMode(string mode)
    {
        return mode.Equals("Manual", StringComparison.OrdinalIgnoreCase)
               || mode.Equals("Automatic", StringComparison.OrdinalIgnoreCase)
               || mode.Equals("Disabled", StringComparison.OrdinalIgnoreCase);
    }

    private static string ToScMode(string mode)
    {
        if (mode.Equals("Automatic", StringComparison.OrdinalIgnoreCase))
        {
            return "auto";
        }

        if (mode.Equals("Disabled", StringComparison.OrdinalIgnoreCase))
        {
            return "disabled";
        }

        return "demand";
    }
}
