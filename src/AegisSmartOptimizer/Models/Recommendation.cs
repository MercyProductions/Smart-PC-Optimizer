using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class Recommendation : ObservableObject
{
    private bool _isSelected;

    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public RecommendationSeverity Severity { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Problem { get; init; } = string.Empty;
    public string WhyItMatters { get; init; } = string.Empty;
    public string SuggestedFix { get; init; } = string.Empty;
    public RiskLevel RiskLevel { get; init; }
    public bool Reversible { get; init; }
    public bool ConfirmationRequired { get; init; }
    public int ImpactScore { get; init; }
    public bool IsAdvancedFix => RiskLevel != RiskLevel.Low || !Reversible || ConfirmationRequired;
    public string FixGroup => IsAdvancedFix ? "Advanced Fix" : "Safe Fix";

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
