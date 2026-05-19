namespace AegisSmartOptimizer.Models;

public sealed class AegisPluginDescriptor
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string Version { get; init; } = "1.0.0";
    public string Description { get; init; } = string.Empty;
    public string EntryPoint { get; init; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public bool IsBuiltIn { get; init; }
}
