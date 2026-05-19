namespace AegisSmartOptimizer.Models;

public sealed class CleanupExecutionResult
{
    public bool DryRun { get; init; }
    public long BytesRecovered { get; init; }
    public long EstimatedBytes { get; init; }
    public int FilesDeleted { get; init; }
    public int FilesPreviewed { get; init; }
    public List<string> FixedItems { get; init; } = [];
    public List<string> SkippedItems { get; init; } = [];
    public List<string> Warnings { get; init; } = [];
    public List<string> Messages { get; init; } = [];

    public string Summary => DryRun
        ? $"Dry run previewed {FilesPreviewed} file(s) and estimated {AegisSmartOptimizer.Utilities.Formatters.FormatBytes(EstimatedBytes)} recoverable."
        : $"Recovered {AegisSmartOptimizer.Utilities.Formatters.FormatBytes(BytesRecovered)} from {FilesDeleted} file(s).";
}
