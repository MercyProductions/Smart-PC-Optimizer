namespace AegisSmartOptimizer.Models;

public sealed class RollbackRecord
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public RollbackActionKind ActionKind { get; init; }
    public string Name { get; init; } = string.Empty;
    public string OriginalLocation { get; init; } = string.Empty;
    public string BackupLocation { get; init; } = string.Empty;
    public string Payload { get; init; } = string.Empty;
    public bool Applied { get; set; }
}
