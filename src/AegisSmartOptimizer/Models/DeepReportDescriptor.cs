namespace AegisSmartOptimizer.Models;

public sealed class DeepReportDescriptor
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string LastOutputPath { get; set; } = string.Empty;
}
