namespace AegisSmartOptimizer.Models;

public sealed class SystemReadinessReport
{
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public int Score { get; init; }
    public List<string> LaunchBlockers { get; init; } = [];
    public List<string> MissingRuntimes { get; init; } = [];
    public List<string> SecurityConflicts { get; init; } = [];
    public List<string> AntiCheatAndGameRisks { get; init; } = [];
    public List<string> TroubleshooterHandoffPaths { get; init; } = [];
    public string Summary { get; init; } = string.Empty;
}
