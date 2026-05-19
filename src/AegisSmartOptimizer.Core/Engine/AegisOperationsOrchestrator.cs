using AegisSmartOptimizer.Core.Agents;
using AegisSmartOptimizer.Core.Contracts;
using AegisSmartOptimizer.Core.Logging;
using AegisSmartOptimizer.Core.Rules;

namespace AegisSmartOptimizer.Core.Engine;

public sealed class AegisOperationsOrchestrator
{
    private readonly AegisAgentRegistry _registry;
    private readonly RulesEngine _rulesEngine;
    private readonly AegisStructuredLogger _logger;
    private readonly string _dataRoot;

    public AegisOperationsOrchestrator(AegisAgentRegistry registry, RulesEngine rulesEngine, AegisStructuredLogger logger, string dataRoot)
    {
        _registry = registry;
        _rulesEngine = rulesEngine;
        _logger = logger;
        _dataRoot = dataRoot;
    }

    public IReadOnlyList<IAegisAgent> Agents => _registry.Agents;
    public IReadOnlyList<RuleDefinition> Rules => _rulesEngine.Rules;
    public IReadOnlyList<ScanMode> ScanModes => Enum.GetValues<ScanMode>();

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_dataRoot);
        await _logger.InitializeAsync(cancellationToken);
    }

    public async Task<OperationsSnapshot> RunScanAsync(ScanMode mode, IReadOnlyDictionary<string, double> signals, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        var correlationId = Guid.NewGuid().ToString("N");
        await _logger.WriteAsync(LogKind.Scan, "AegisOperationsOrchestrator", OperationSeverity.Info, $"Starting {mode} scan.", correlationId, cancellationToken: cancellationToken);

        var context = new AgentScanContext(mode, signals, _dataRoot, DryRun: true);
        var results = new List<AgentScanResult>();
        foreach (var agent in _registry.Agents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await agent.ScanAsync(context, cancellationToken);
            results.Add(result);
            await _logger.WriteAsync(
                LogKind.Scan,
                agent.Name,
                result.Findings.Count == 0 ? OperationSeverity.Info : OperationSeverity.Suggested,
                $"{agent.Name} completed with score {result.Score} and {result.Findings.Count} finding(s).",
                correlationId,
                new Dictionary<string, string> { ["agent"] = agent.Kind.ToString(), ["mode"] = mode.ToString() },
                cancellationToken);
        }

        var rules = _rulesEngine.Evaluate(signals).Where(r => r.Triggered).ToList();
        foreach (var rule in rules)
        {
            await _logger.WriteAsync(LogKind.Optimization, "RulesEngine", rule.Severity, $"Rule triggered: {rule.Name}.", correlationId, new Dictionary<string, string> { ["observed"] = rule.ObservedValue.ToString("0.##"), ["actions"] = rule.ActionSummary }, cancellationToken);
        }

        var overallScore = results.Count == 0 ? 100 : (int)Math.Round(results.Average(r => r.Score));
        var snapshot = new OperationsSnapshot(DateTimeOffset.Now, mode, overallScore, results, rules, "Core runtime available", results.Count + rules.Count + 1);
        await _logger.WriteAsync(LogKind.Performance, "AegisOperationsOrchestrator", OperationSeverity.Info, $"Completed {mode} scan with ecosystem score {overallScore}.", correlationId, cancellationToken: cancellationToken);
        return snapshot;
    }

    public async Task<IReadOnlyList<StructuredLogEntry>> ReadRecentLogsAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        return await _logger.ReadRecentAsync(count, cancellationToken);
    }

    public static AegisOperationsOrchestrator CreateDefault(string dataRoot)
    {
        var logger = new AegisStructuredLogger(
        [
            new SQLiteStructuredLogStore(Path.Combine(dataRoot, "Operations", "aegis-core.db")),
            new JsonSnapshotLogStore(Path.Combine(dataRoot, "Operations", "Snapshots")),
            new RotatingFileLogStore(Path.Combine(dataRoot, "Operations", "Logs"))
        ]);

        return new AegisOperationsOrchestrator(AegisAgentRegistry.CreateDefault(), RulesEngine.CreateDefault(), logger, Path.Combine(dataRoot, "Operations"));
    }
}
