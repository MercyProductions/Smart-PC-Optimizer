namespace AegisSmartOptimizer.Models;

public sealed class GamingOptimizationFinding
{
    public string Area { get; init; } = string.Empty;
    public string Finding { get; init; } = string.Empty;
    public string Recommendation { get; init; } = string.Empty;
    public RiskLevel RiskLevel { get; init; }
    public bool RequiresApproval { get; init; } = true;
}
