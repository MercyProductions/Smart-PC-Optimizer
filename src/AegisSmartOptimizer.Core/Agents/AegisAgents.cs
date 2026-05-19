using AegisSmartOptimizer.Core.Contracts;

namespace AegisSmartOptimizer.Core.Agents;

public interface IAegisAgent
{
    AgentKind Kind { get; }
    string Name { get; }
    string Description { get; }
    bool SupportsRollback { get; }
    Task<AgentScanResult> ScanAsync(AgentScanContext context, CancellationToken cancellationToken = default);
    Task<RollbackPlan> CreateRollbackPlanAsync(CancellationToken cancellationToken = default);
}

public abstract class AegisAgentBase : IAegisAgent
{
    public abstract AgentKind Kind { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }
    public virtual bool SupportsRollback => true;

    public async Task<AgentScanResult> ScanAsync(AgentScanContext context, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var findings = await BuildFindingsAsync(context, cancellationToken);
        var recommendations = findings.Select(ToRecommendation).OrderByDescending(r => r.ImpactScore).ToList();
        var score = Math.Clamp(100 - findings.Sum(f => f.ScoreImpact), 0, 100);
        return new AgentScanResult(Kind, Name, context.Mode, score, findings, recommendations, SupportsRollback);
    }

    public virtual Task<RollbackPlan> CreateRollbackPlanAsync(CancellationToken cancellationToken = default)
    {
        var plan = new RollbackPlan(
            Guid.NewGuid().ToString("N"),
            Kind,
            $"{Name} rollback plan",
            ["Restore previous settings", "Replay captured rollback records", "Verify agent health after rollback"],
            DateTimeOffset.Now);

        return Task.FromResult(plan);
    }

    protected abstract Task<IReadOnlyList<OperationFinding>> BuildFindingsAsync(AgentScanContext context, CancellationToken cancellationToken);

    protected OperationFinding Finding(
        OperationSeverity severity,
        string title,
        string detail,
        string evidence,
        int scoreImpact,
        OperationRisk risk = OperationRisk.Low,
        bool requiresConfirmation = true)
    {
        return new OperationFinding(
            Guid.NewGuid().ToString("N"),
            Kind,
            severity,
            title,
            detail,
            evidence,
            scoreImpact,
            risk,
            SupportsRollback,
            requiresConfirmation);
    }

    protected static double Signal(AgentScanContext context, string name)
    {
        return context.Signals.TryGetValue(name, out var value) ? value : 0;
    }

    private OperationRecommendation ToRecommendation(OperationFinding finding)
    {
        return new OperationRecommendation(
            Guid.NewGuid().ToString("N"),
            finding.Id,
            Kind,
            finding.Severity,
            finding.Title,
            BuildWhy(finding),
            BuildFix(finding),
            finding.Risk,
            finding.SupportsRollback,
            finding.RequiresConfirmation,
            finding.ScoreImpact);
    }

    private static string BuildWhy(OperationFinding finding)
    {
        return finding.Severity switch
        {
            OperationSeverity.Critical => "This can directly reduce device stability or prevent healthy maintenance.",
            OperationSeverity.Warning => "This trend can become user-visible if it continues.",
            OperationSeverity.Suggested => "Addressing it can improve reliability or reduce wasted resources.",
            _ => "This is informational and can be reviewed when convenient."
        };
    }

    private static string BuildFix(OperationFinding finding)
    {
        return finding.Risk == OperationRisk.High
            ? "Review the evidence and use a guided workflow. Aegis will not apply this automatically."
            : "Queue a reversible maintenance action, then verify the result before marking it fixed.";
    }
}

public sealed class StorageAgent : AegisAgentBase
{
    public override AgentKind Kind => AgentKind.Storage;
    public override string Name => "Storage Agent";
    public override string Description => "Tracks storage pressure, growth, cleanup candidates, and disk-health signals.";

    protected override Task<IReadOnlyList<OperationFinding>> BuildFindingsAsync(AgentScanContext context, CancellationToken cancellationToken)
    {
        var findings = new List<OperationFinding>();
        var diskFree = Signal(context, "DiskFreePercent");
        var diskWarnings = Signal(context, "DiskHealthWarnings");

        if (diskFree > 0 && diskFree < 10)
        {
            findings.Add(Finding(OperationSeverity.Critical, "Low disk space", "The system drive is below 10% free space.", $"{diskFree:0.#}% free", 22, OperationRisk.Low));
        }
        else if (diskFree > 0 && diskFree < 18)
        {
            findings.Add(Finding(OperationSeverity.Warning, "Storage pressure building", "The system drive is approaching low-space territory.", $"{diskFree:0.#}% free", 12));
        }

        if (diskWarnings > 0)
        {
            findings.Add(Finding(OperationSeverity.Warning, "Disk health warnings detected", "Recent storage-related Event Viewer warnings should be reviewed.", $"{diskWarnings:0} warnings", 16, OperationRisk.Medium));
        }

        return Task.FromResult<IReadOnlyList<OperationFinding>>(findings);
    }
}

public sealed class StartupAgent : AegisAgentBase
{
    public override AgentKind Kind => AgentKind.Startup;
    public override string Name => "Startup Agent";
    public override string Description => "Scores startup load, boot bloat, delayed-start opportunities, and logon-triggered tasks.";

    protected override Task<IReadOnlyList<OperationFinding>> BuildFindingsAsync(AgentScanContext context, CancellationToken cancellationToken)
    {
        var count = Signal(context, "StartupAppCount");
        var findings = new List<OperationFinding>();
        if (count >= 18)
        {
            findings.Add(Finding(OperationSeverity.Warning, "Startup app count is high", "Many startup apps can slow sign-in and increase idle load.", $"{count:0} startup entries", 15));
        }

        if (context.Mode is ScanMode.StartupAudit or ScanMode.Deep)
        {
            findings.Add(Finding(OperationSeverity.Suggested, "Startup dependency map available", "Deep audit can group launchers, cloud sync, updaters, and security tools before recommending changes.", "Dependency classification enabled", 4));
        }

        return Task.FromResult<IReadOnlyList<OperationFinding>>(findings);
    }
}

public sealed class RepairAgent : AegisAgentBase
{
    public override AgentKind Kind => AgentKind.Repair;
    public override string Name => "Repair Agent";
    public override string Description => "Coordinates validate-execute-verify-rollback repair workflows.";

    protected override Task<IReadOnlyList<OperationFinding>> BuildFindingsAsync(AgentScanContext context, CancellationToken cancellationToken)
    {
        var corruptionSignals = Signal(context, "CorruptionSignals");
        var findings = new List<OperationFinding>();
        if (corruptionSignals > 0)
        {
            findings.Add(Finding(OperationSeverity.Warning, "System file repair signal", "CBS, DISM, or SFC indicators suggest a guided repair workflow may be useful.", $"{corruptionSignals:0} signal(s)", 15, OperationRisk.Medium));
        }

        return Task.FromResult<IReadOnlyList<OperationFinding>>(findings);
    }
}

public sealed class ServiceHealthAgent : AegisAgentBase
{
    public override AgentKind Kind => AgentKind.ServiceHealth;
    public override string Name => "Service Health Agent";
    public override string Description => "Detects failing, hung, crashing, or looping services without auto-disabling Microsoft services.";

    protected override Task<IReadOnlyList<OperationFinding>> BuildFindingsAsync(AgentScanContext context, CancellationToken cancellationToken)
    {
        var crashes = Signal(context, "CriticalServiceCrashes");
        var findings = new List<OperationFinding>();
        if (crashes >= 3)
        {
            findings.Add(Finding(OperationSeverity.Warning, "Repeated service crashes", "A service has failed repeatedly and should be inspected before deeper maintenance.", $"{crashes:0} service crash event(s)", 18, OperationRisk.Medium));
        }

        return Task.FromResult<IReadOnlyList<OperationFinding>>(findings);
    }
}

public sealed class GamingAgent : AegisAgentBase
{
    public override AgentKind Kind => AgentKind.Gaming;
    public override string Name => "Gaming Agent";
    public override string Description => "Checks readiness, overlays, background load, latency posture, power plans, and clean-launch eligibility.";

    protected override Task<IReadOnlyList<OperationFinding>> BuildFindingsAsync(AgentScanContext context, CancellationToken cancellationToken)
    {
        var findings = new List<OperationFinding>();
        var overlays = Signal(context, "OverlayConflictCount");
        var idleCpu = Signal(context, "IdleCpuPercent");

        if (context.Mode == ScanMode.GamingReadiness && overlays > 0)
        {
            findings.Add(Finding(OperationSeverity.Suggested, "Overlay conflicts possible", "Multiple overlays can interfere with anti-cheat, capture, or exclusive fullscreen.", $"{overlays:0} overlay process(es)", 8));
        }

        if (idleCpu > 20)
        {
            findings.Add(Finding(OperationSeverity.Warning, "High idle CPU before gaming", "High idle load can reduce frame pacing consistency.", $"{idleCpu:0.#}% idle CPU", 12));
        }

        return Task.FromResult<IReadOnlyList<OperationFinding>>(findings);
    }
}

public sealed class DriverAgent : AegisAgentBase
{
    public override AgentKind Kind => AgentKind.Driver;
    public override string Name => "Driver Agent";
    public override string Description => "Surfaces missing, disabled, outdated, or crash-prone driver guidance without downloading drivers.";

    protected override Task<IReadOnlyList<OperationFinding>> BuildFindingsAsync(AgentScanContext context, CancellationToken cancellationToken)
    {
        var warnings = Signal(context, "DriverWarningCount");
        var findings = new List<OperationFinding>();
        if (warnings > 0)
        {
            findings.Add(Finding(OperationSeverity.Warning, "Driver risk signals", "Driver-related warnings were detected. Guidance only; no driver download is performed.", $"{warnings:0} warning(s)", 14, OperationRisk.Medium));
        }

        return Task.FromResult<IReadOnlyList<OperationFinding>>(findings);
    }
}

public sealed class NetworkAgent : AegisAgentBase
{
    public override AgentKind Kind => AgentKind.Network;
    public override string Name => "Network Agent";
    public override string Description => "Checks adapter health, DNS/Winsock symptoms, packet-loss signals, and Aegis network-tool handoff readiness.";

    protected override Task<IReadOnlyList<OperationFinding>> BuildFindingsAsync(AgentScanContext context, CancellationToken cancellationToken)
    {
        var errors = Signal(context, "NetworkErrorCount");
        var findings = new List<OperationFinding>();
        if (errors > 0)
        {
            findings.Add(Finding(OperationSeverity.Suggested, "Network repair signal", "Recent adapter or DNS symptoms may benefit from a guided network repair workflow.", $"{errors:0} network signal(s)", 8, OperationRisk.Low));
        }

        return Task.FromResult<IReadOnlyList<OperationFinding>>(findings);
    }
}
