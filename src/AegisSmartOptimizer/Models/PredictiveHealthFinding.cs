namespace AegisSmartOptimizer.Models;

public sealed class PredictiveHealthFinding
{
    public RecommendationSeverity Severity { get; init; }
    public string Signal { get; init; } = string.Empty;
    public string Trend { get; init; } = string.Empty;
    public string RiskAssessment { get; init; } = string.Empty;
    public string PreventativeAction { get; init; } = string.Empty;
    public int Confidence { get; init; }
}
