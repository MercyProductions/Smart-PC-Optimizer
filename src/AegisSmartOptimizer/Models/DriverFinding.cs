namespace AegisSmartOptimizer.Models;

public sealed class DriverFinding
{
    public string DeviceName { get; init; } = string.Empty;
    public string DriverVersion { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Risk { get; init; } = string.Empty;
    public string Guidance { get; init; } = string.Empty;
}
