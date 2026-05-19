using System.Diagnostics;
using System.Text.Json;
using AegisSmartOptimizer.Core.Contracts;
using AegisSmartOptimizer.Core.Engine;
using AegisSmartOptimizer.Core.Ipc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AegisSmartOptimizer.Service;

public sealed class AegisCoreWorker : BackgroundService
{
    private readonly AegisOperationsOrchestrator _orchestrator;
    private readonly ILogger<AegisCoreWorker> _logger;
    private readonly NamedPipeIpcServer _ipcServer;
    private OperationsSnapshot? _lastSnapshot;

    public AegisCoreWorker(AegisOperationsOrchestrator orchestrator, ILogger<AegisCoreWorker> logger)
    {
        _orchestrator = orchestrator;
        _logger = logger;
        _ipcServer = new NamedPipeIpcServer(HandleRequestAsync);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _orchestrator.InitializeAsync(stoppingToken);
        _logger.LogInformation("Aegis Core Service starting with least-privilege scheduled monitoring.");

        var ipcTask = _ipcServer.RunAsync(stoppingToken);
        var monitorTask = RunMaintenanceLoopAsync(stoppingToken);
        await Task.WhenAll(ipcTask, monitorTask);
    }

    private async Task RunMaintenanceLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        _lastSnapshot = await _orchestrator.RunScanAsync(ScanMode.Quick, BuildServiceSignals(), cancellationToken);

        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            _lastSnapshot = await _orchestrator.RunScanAsync(ScanMode.Quick, BuildServiceSignals(), cancellationToken);
        }
    }

    private async Task<IpcResponse> HandleRequestAsync(IpcEnvelope request, CancellationToken cancellationToken)
    {
        try
        {
            switch (request.Action)
            {
                case "status":
                    return new IpcResponse(request.Id, true, "Aegis Core Service online.", JsonSerializer.Serialize(new
                    {
                        started = Process.GetCurrentProcess().StartTime,
                        agentCount = _orchestrator.Agents.Count,
                        scanModes = _orchestrator.ScanModes.Select(m => m.ToString()),
                        lastScore = _lastSnapshot?.OverallScore
                    }));

                case "scan":
                    var scan = JsonSerializer.Deserialize<ScanRequest>(request.PayloadJson) ?? new ScanRequest(ScanMode.Standard);
                    _lastSnapshot = await _orchestrator.RunScanAsync(scan.Mode, BuildServiceSignals(), cancellationToken);
                    return new IpcResponse(request.Id, true, $"Completed {scan.Mode} scan.", JsonSerializer.Serialize(_lastSnapshot));

                case "modes":
                    return new IpcResponse(request.Id, true, "Scan modes available.", JsonSerializer.Serialize(_orchestrator.ScanModes));

                default:
                    return new IpcResponse(request.Id, false, $"Unknown action '{request.Action}'.", string.Empty);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "IPC request failed.");
            return new IpcResponse(request.Id, false, ex.Message, string.Empty);
        }
    }

    private static IReadOnlyDictionary<string, double> BuildServiceSignals()
    {
        var systemDrive = DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady && d.Name.Equals(Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase));
        var diskFree = systemDrive is null || systemDrive.TotalSize == 0
            ? 0
            : (double)systemDrive.AvailableFreeSpace / systemDrive.TotalSize * 100;

        return new Dictionary<string, double>
        {
            ["DiskFreePercent"] = diskFree,
            ["StartupAppCount"] = 0,
            ["RamUsagePercent"] = 0,
            ["CriticalServiceCrashes"] = 0,
            ["DiskHealthWarnings"] = 0,
            ["DriverWarningCount"] = 0,
            ["NetworkErrorCount"] = 0,
            ["IdleCpuPercent"] = 0,
            ["OverlayConflictCount"] = 0,
            ["CorruptionSignals"] = 0
        };
    }

    private sealed record ScanRequest(ScanMode Mode);
}
