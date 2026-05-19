namespace AegisSmartOptimizer.Models;

public sealed class ScanReport
{
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public HealthSnapshot Snapshot { get; init; } = new();
    public List<Recommendation> Recommendations { get; init; } = [];
    public List<CleanupTarget> CleanupTargets { get; init; } = [];
    public List<StartupItem> StartupItems { get; init; } = [];
    public List<ProcessItem> ProcessItems { get; init; } = [];
    public List<ServiceItem> ServiceItems { get; init; } = [];
    public List<string> FixedItems { get; init; } = [];
    public List<string> SkippedItems { get; init; } = [];
    public List<string> Warnings { get; init; } = [];
    public long SpaceRecoveredBytes { get; set; }
    public string? ReportJsonPath { get; set; }
    public string? ReportTextPath { get; set; }
    public string? ReportPdfPath { get; set; }
}
