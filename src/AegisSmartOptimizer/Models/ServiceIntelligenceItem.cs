namespace AegisSmartOptimizer.Models;

public sealed class ServiceIntelligenceItem
{
    public string Name { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Classification { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string StartMode { get; init; } = string.Empty;
    public string Issue { get; init; } = string.Empty;
    public string Recommendation { get; init; } = string.Empty;
    public RiskLevel RiskLevel { get; init; }
}
