namespace AegisSmartOptimizer.Models;

public sealed class MaintenanceInsight
{
    public string Area { get; init; } = string.Empty;
    public string Finding { get; init; } = string.Empty;
    public string SuggestedFix { get; init; } = string.Empty;
    public int RecurrenceCount { get; init; }
    public RiskLevel RiskLevel { get; init; }
    public bool LearnedFromIgnoreList { get; init; }
}
