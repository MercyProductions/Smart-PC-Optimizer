using AegisSmartOptimizer.Core.Contracts;

namespace AegisSmartOptimizer.Core.Rules;

public sealed class RulesEngine
{
    private readonly IReadOnlyList<RuleDefinition> _rules;

    public RulesEngine(IEnumerable<RuleDefinition> rules)
    {
        _rules = rules.ToList();
    }

    public IReadOnlyList<RuleDefinition> Rules => _rules;

    public IReadOnlyList<RuleEvaluationResult> Evaluate(IReadOnlyDictionary<string, double> signals)
    {
        var results = new List<RuleEvaluationResult>();
        foreach (var rule in _rules.Where(r => r.Enabled))
        {
            signals.TryGetValue(rule.Signal, out var observed);
            var triggered = Matches(rule.Operator, observed, rule.Threshold);
            results.Add(new RuleEvaluationResult(
                rule.Id,
                rule.Name,
                triggered,
                observed,
                triggered ? string.Join(", ", rule.Actions.Select(a => a.ToString())) : "No action",
                SeverityFor(rule, triggered)));
        }

        return results;
    }

    public static RulesEngine CreateDefault()
    {
        return new RulesEngine(
        [
            new RuleDefinition("startup.threshold", "Startup apps exceed threshold", "StartupAppCount", ">=", 18, [RuleActionKind.Recommend, RuleActionKind.Alert], true, "Warn when startup bloat crosses the configured threshold."),
            new RuleDefinition("ram.sustained", "RAM usage sustained high", "RamUsagePercent", ">=", 85, [RuleActionKind.Recommend, RuleActionKind.QueueMaintenance], true, "Recommend memory pressure review when RAM stays high."),
            new RuleDefinition("disk.low", "Disk space below threshold", "DiskFreePercent", "<", 15, [RuleActionKind.Alert, RuleActionKind.QueueMaintenance], true, "Trigger safe cleanup recommendation on low storage."),
            new RuleDefinition("service.crashes", "Critical service crashes repeatedly", "CriticalServiceCrashes", ">=", 3, [RuleActionKind.Alert, RuleActionKind.SuggestRepair], true, "Escalate repeated service failures into a guided workflow."),
            new RuleDefinition("thermal.audit", "Thermal audit threshold", "CpuTemperatureCelsius", ">=", 90, [RuleActionKind.Alert, RuleActionKind.Recommend], true, "Flag possible throttling or cooling issues.")
        ]);
    }

    private static bool Matches(string op, double observed, double threshold)
    {
        return op switch
        {
            ">" => observed > threshold,
            ">=" => observed >= threshold,
            "<" => observed < threshold && observed > 0,
            "<=" => observed <= threshold && observed > 0,
            "==" => Math.Abs(observed - threshold) < 0.001,
            _ => false
        };
    }

    private static OperationSeverity SeverityFor(RuleDefinition rule, bool triggered)
    {
        if (!triggered)
        {
            return OperationSeverity.Info;
        }

        return rule.Actions.Contains(RuleActionKind.Alert) ? OperationSeverity.Warning : OperationSeverity.Suggested;
    }
}
