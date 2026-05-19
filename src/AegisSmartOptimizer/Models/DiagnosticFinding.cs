namespace AegisSmartOptimizer.Models;

public sealed class DiagnosticFinding
{
    public RecommendationSeverity Severity { get; init; }
    public string Area { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Details { get; init; } = string.Empty;
    public string SafeRepairShortcut { get; init; } = string.Empty;
}
