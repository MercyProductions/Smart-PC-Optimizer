using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class AppProfile : ObservableObject
{
    private bool _isActive;

    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string TargetPowerPlan { get; init; } = string.Empty;
    public string NotificationMode { get; init; } = string.Empty;
    public string MaintenanceBehavior { get; init; } = string.Empty;
    public List<string> ReversibleSettings { get; init; } = [];
    public List<string> RecommendedActions { get; init; } = [];

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }
}
