using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class HealthTimelinePoint
{
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public int HealthScore { get; init; }
    public long StorageFreeBytes { get; init; }
    public long RecoverableBytes { get; init; }
    public int StartupAppCount { get; init; }
    public int BackgroundProcessCount { get; init; }
    public int FailedServiceCount { get; init; }
    public int CriticalEventCount { get; init; }
    public string WindowsUpdateStatus { get; init; } = string.Empty;
    public string SecurityStatus { get; init; } = string.Empty;

    public string DateLabel => CreatedAt.ToString("MMM d");
    public string StorageFreeDisplay => Formatters.FormatBytes(StorageFreeBytes);
    public string RecoverableDisplay => Formatters.FormatBytes(RecoverableBytes);
    public double ScoreBarWidth => Math.Clamp(HealthScore, 0, 100) * 2.2;
}
