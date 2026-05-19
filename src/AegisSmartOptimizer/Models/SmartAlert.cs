namespace AegisSmartOptimizer.Models;

public sealed class SmartAlert
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public RecommendationSeverity Severity { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Details { get; init; } = string.Empty;
    public string SuggestedAction { get; init; } = string.Empty;
    public bool RequiresUserApproval { get; init; } = true;
    public bool IsAcknowledged { get; set; }
}
