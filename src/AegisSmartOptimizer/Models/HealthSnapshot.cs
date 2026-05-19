namespace AegisSmartOptimizer.Models;

public sealed class HealthSnapshot
{
    public int HealthScore { get; init; } = 100;
    public double CpuUsagePercent { get; init; }
    public double MemoryUsagePercent { get; init; }
    public double DiskUsagePercent { get; init; }
    public string BootHealth { get; init; } = "Unknown";
    public string StorageStatus { get; init; } = "Unknown";
    public string StartupImpact { get; init; } = "Unknown";
    public string BackgroundProcessLoad { get; init; } = "Unknown";
    public string WindowsUpdateStatus { get; init; } = "Not checked";
    public string SecurityStatus { get; init; } = "Not checked";
    public DateTimeOffset? LastScanTime { get; init; }
    public long EstimatedRecoverableBytes { get; init; }
    public string BootTimeEstimate { get; init; } = "Unknown";
    public long IdleMemoryBytes { get; init; }
    public int StartupAppCount { get; init; }
    public long SystemDriveFreeBytes { get; init; }
    public int BackgroundProcessCount { get; init; }
    public int FailedServiceCount { get; init; }
    public int CriticalEventCount { get; init; }
}
