using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Automation;

public sealed class LocalRulesAutomationEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public LocalRulesAutomationEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string RulesFile => Path.Combine(_paths.Automation, "local-rules.json");

    public async Task<IReadOnlyList<AegisLocalAutomationRule>> LoadRulesAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var rules = await _store.ReadAsync<List<AegisLocalAutomationRule>>(RulesFile, cancellationToken);
        if (rules is { Count: > 0 })
        {
            return rules;
        }

        rules =
        [
            Rule("rule.cpu-temp-alert", "CPU temperature alert", "CpuTemperatureCelsius", ">", 88, AegisAutomationActionKind.Alert, AegisTaskPriority.High, false, false),
            Rule("rule.low-disk-recommendation", "Low disk cleanup recommendation", "DiskFreePercent", "<", 15, AegisAutomationActionKind.CleanupRecommendation, AegisTaskPriority.High, true, true),
            Rule("rule.startup-audit", "Slow startup audit suggestion", "BootTimeSeconds", ">", 45, AegisAutomationActionKind.StartupAuditSuggestion, AegisTaskPriority.Normal, true, false),
            Rule("rule.repeated-crash-bundle", "Repeated crashes diagnostic bundle", "AppHangCount", ">=", 3, AegisAutomationActionKind.DiagnosticPackage, AegisTaskPriority.Critical, true, true),
            Rule("rule.service-repair-suggestion", "Service crash repair suggestion", "CriticalServiceCrashes", ">=", 2, AegisAutomationActionKind.RepairWorkflowSuggestion, AegisTaskPriority.Critical, true, true)
        ];

        await _store.WriteAsync(RulesFile, rules, cancellationToken);
        return rules;
    }

    public async Task<IReadOnlyList<AegisLocalAutomationRule>> EvaluateAsync(IReadOnlyDictionary<string, double> signals, CancellationToken cancellationToken = default)
    {
        var evaluated = (await LoadRulesAsync(cancellationToken))
            .Select(rule => Evaluate(rule, signals))
            .ToList();

        await _store.WriteAsync(RulesFile, evaluated, cancellationToken);
        return evaluated;
    }

    private static AegisLocalAutomationRule Evaluate(AegisLocalAutomationRule rule, IReadOnlyDictionary<string, double> signals)
    {
        if (!rule.Enabled)
        {
            return rule with { LastEvaluated = DateTimeOffset.Now, LastResult = "Disabled by user." };
        }

        signals.TryGetValue(rule.TriggerMetric, out var value);
        var matched = rule.Operator switch
        {
            ">" => value > rule.Threshold,
            ">=" => value >= rule.Threshold,
            "<" => value > 0 && value < rule.Threshold,
            "<=" => value > 0 && value <= rule.Threshold,
            "==" => Math.Abs(value - rule.Threshold) < 0.001,
            _ => false
        };

        var result = matched
            ? $"{rule.Action} queued as recommendation only. Current {rule.TriggerMetric}: {value:0.##}."
            : $"No action. Current {rule.TriggerMetric}: {value:0.##}.";

        return rule with { LastEvaluated = DateTimeOffset.Now, LastResult = result };
    }

    private static AegisLocalAutomationRule Rule(
        string id,
        string name,
        string metric,
        string op,
        double threshold,
        AegisAutomationActionKind action,
        AegisTaskPriority priority,
        bool enabled,
        bool confirmation)
    {
        return new AegisLocalAutomationRule(id, name, metric, op, threshold, action, priority, enabled, confirmation, DateTimeOffset.MinValue, "Not evaluated.");
    }
}
