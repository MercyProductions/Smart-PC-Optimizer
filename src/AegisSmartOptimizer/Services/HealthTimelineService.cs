using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class HealthTimelineService
{
    private readonly AppDataStore _store;

    public HealthTimelineService(AppDataStore store)
    {
        _store = store;
    }

    public async Task RecordScanAsync(ScanReport report)
    {
        await _store.AddHealthTimelinePointAsync(new HealthTimelinePoint
        {
            CreatedAt = report.CreatedAt,
            HealthScore = report.Snapshot.HealthScore,
            StorageFreeBytes = report.Snapshot.SystemDriveFreeBytes,
            RecoverableBytes = report.Snapshot.EstimatedRecoverableBytes,
            StartupAppCount = report.Snapshot.StartupAppCount,
            BackgroundProcessCount = report.Snapshot.BackgroundProcessCount,
            FailedServiceCount = report.Snapshot.FailedServiceCount,
            CriticalEventCount = report.Snapshot.CriticalEventCount,
            WindowsUpdateStatus = report.Snapshot.WindowsUpdateStatus,
            SecurityStatus = report.Snapshot.SecurityStatus
        });
    }

    public async Task<IReadOnlyList<HealthTimelinePoint>> LoadAsync()
    {
        return (await _store.LoadHealthTimelineAsync())
            .OrderByDescending(p => p.CreatedAt)
            .ToList();
    }

    public async Task<IReadOnlyList<HealthTimelinePoint>> LoadRecentAsync(int count = 30)
    {
        return (await LoadAsync()).Take(count).ToList();
    }
}
