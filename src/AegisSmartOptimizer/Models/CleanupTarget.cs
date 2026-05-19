using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class CleanupTarget : ObservableObject
{
    private bool _isSelected;

    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public CleanupCategoryKind Kind { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string RootPath { get; init; } = string.Empty;
    public long EstimatedBytes { get; set; }
    public int FileCount { get; set; }
    public RiskLevel RiskLevel { get; init; } = RiskLevel.Low;
    public bool RequiresExplicitConsent { get; init; }
    public bool IsBrowserData => Kind == CleanupCategoryKind.BrowserCache;
    public List<string> FilePaths { get; init; } = [];

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string SizeDisplay => Formatters.FormatBytes(EstimatedBytes);
    public string ConsentLabel => RequiresExplicitConsent ? "Ask first" : "Safe";
}
