using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class StartupItem : ObservableObject
{
    private bool _isEnabled = true;
    private bool _isSelected;

    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Name { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public string Publisher { get; init; } = "Unknown";
    public StartupSourceKind SourceKind { get; init; }
    public string Source { get; init; } = string.Empty;
    public string SourceLocation { get; init; } = string.Empty;
    public string EstimatedImpact { get; init; } = "Unknown";
    public RiskLevel RiskLevel { get; init; } = RiskLevel.Low;
    public string Recommendation { get; init; } = "Review";

    public bool IsEnabled
    {
        get => _isEnabled;
        set => SetProperty(ref _isEnabled, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
