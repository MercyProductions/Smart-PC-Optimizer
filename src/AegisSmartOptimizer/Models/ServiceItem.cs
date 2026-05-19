using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class ServiceItem : ObservableObject
{
    private bool _isSelected;

    public string Name { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string StartMode { get; init; } = string.Empty;
    public string PathName { get; init; } = string.Empty;
    public bool IsMicrosoftService { get; init; }
    public bool IsFailedOrStoppedAutoStart { get; init; }
    public RiskLevel RiskLevel { get; init; }
    public string Recommendation { get; init; } = string.Empty;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
