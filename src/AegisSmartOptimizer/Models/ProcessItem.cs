using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class ProcessItem : ObservableObject
{
    private bool _isSelected;
    private bool _isIgnored;

    public int ProcessId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Path { get; init; } = "Unavailable";
    public string Publisher { get; init; } = "Unknown";
    public double CpuPercent { get; init; }
    public long MemoryBytes { get; init; }
    public string DiskUsage { get; init; } = "Measured by Windows";
    public string GpuUsage { get; init; } = "Unavailable";
    public bool IsSystemCritical { get; init; }
    public RiskLevel RiskLevel { get; init; }
    public string Recommendation { get; init; } = string.Empty;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public bool IsIgnored
    {
        get => _isIgnored;
        set => SetProperty(ref _isIgnored, value);
    }

    public string MemoryDisplay => Formatters.FormatBytes(MemoryBytes);
}
