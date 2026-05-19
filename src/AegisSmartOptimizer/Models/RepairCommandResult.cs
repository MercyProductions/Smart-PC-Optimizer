namespace AegisSmartOptimizer.Models;

public sealed class RepairCommandResult
{
    public string Name { get; init; } = string.Empty;
    public int ExitCode { get; init; }
    public string Output { get; init; } = string.Empty;
    public DateTimeOffset CompletedAt { get; init; } = DateTimeOffset.Now;
    public bool RequiresAdminHint { get; init; }
}
