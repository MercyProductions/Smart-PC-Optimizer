using AegisSmartOptimizer.ViewModels;

namespace AegisSmartOptimizer.Models;

public sealed class NavigationItem
{
    public required string Title { get; init; }
    public required string Glyph { get; init; }
    public required ViewModelBase ViewModel { get; init; }
}
