namespace AegisSmartOptimizer.Models;

public sealed class StartupAnalysisItem
{
    public string Name { get; init; } = string.Empty;
    public string Group { get; init; } = string.Empty;
    public string DependencyHint { get; init; } = string.Empty;
    public string TimingEstimate { get; init; } = string.Empty;
    public string BootImpact { get; init; } = string.Empty;
    public bool SupportsDelayedStart { get; init; }
    public string Recommendation { get; init; } = string.Empty;
    public int ImpactScore { get; init; }
}
