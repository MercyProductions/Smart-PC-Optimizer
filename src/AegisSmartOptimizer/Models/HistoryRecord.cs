namespace AegisSmartOptimizer.Models;

public sealed class HistoryRecord
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public string Action { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Details { get; init; } = string.Empty;
    public long BytesRecovered { get; init; }
    public bool HasRollback { get; init; }
    public string? RollbackId { get; init; }
}
