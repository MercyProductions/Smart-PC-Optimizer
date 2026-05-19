namespace AegisSmartOptimizer.Core.Contracts;

public enum AgentKind
{
    Storage,
    Startup,
    Repair,
    ServiceHealth,
    Gaming,
    Driver,
    Network
}

public enum ScanMode
{
    Quick,
    Standard,
    Deep,
    GamingReadiness,
    Stability,
    StartupAudit,
    ThermalAudit
}

public enum OperationSeverity
{
    Critical,
    Warning,
    Suggested,
    Optional,
    Info
}

public enum OperationRisk
{
    Low,
    Medium,
    High
}

public enum OperationStatus
{
    Queued,
    Running,
    Completed,
    Failed,
    RolledBack,
    Skipped
}

public enum LogKind
{
    Scan,
    Repair,
    Optimization,
    Error,
    Performance,
    Security,
    Ipc
}

public enum RuleActionKind
{
    Recommend,
    Alert,
    SuggestRepair,
    QueueMaintenance
}

public enum WorkflowStepKind
{
    Validate,
    Execute,
    Verify,
    Rollback
}

public enum UpdateChannel
{
    Stable,
    Preview,
    Internal
}

public sealed record AgentScanContext(
    ScanMode Mode,
    IReadOnlyDictionary<string, double> Signals,
    string DataRoot,
    bool DryRun = true);

public sealed record OperationFinding(
    string Id,
    AgentKind Agent,
    OperationSeverity Severity,
    string Title,
    string Detail,
    string Evidence,
    int ScoreImpact,
    OperationRisk Risk,
    bool SupportsRollback,
    bool RequiresConfirmation);

public sealed record OperationRecommendation(
    string Id,
    string FindingId,
    AgentKind Agent,
    OperationSeverity Severity,
    string Problem,
    string WhyItMatters,
    string SuggestedFix,
    OperationRisk Risk,
    bool Reversible,
    bool RequiresConfirmation,
    int ImpactScore);

public sealed record AgentScanResult(
    AgentKind Agent,
    string AgentName,
    ScanMode Mode,
    int Score,
    IReadOnlyList<OperationFinding> Findings,
    IReadOnlyList<OperationRecommendation> Recommendations,
    bool SupportsRollback);

public sealed record RollbackPlan(
    string Id,
    AgentKind Agent,
    string Description,
    IReadOnlyList<string> Steps,
    DateTimeOffset CreatedAt);

public sealed record RuleDefinition(
    string Id,
    string Name,
    string Signal,
    string Operator,
    double Threshold,
    IReadOnlyList<RuleActionKind> Actions,
    bool Enabled,
    string Description);

public sealed record RuleEvaluationResult(
    string RuleId,
    string Name,
    bool Triggered,
    double ObservedValue,
    string ActionSummary,
    OperationSeverity Severity);

public sealed record StructuredLogEntry(
    string Id,
    DateTimeOffset CreatedAt,
    LogKind Kind,
    string Source,
    OperationSeverity Severity,
    string Message,
    string CorrelationId,
    IReadOnlyDictionary<string, string> Properties);

public sealed record OperationsSnapshot(
    DateTimeOffset CreatedAt,
    ScanMode Mode,
    int OverallScore,
    IReadOnlyList<AgentScanResult> AgentResults,
    IReadOnlyList<RuleEvaluationResult> TriggeredRules,
    string ServiceStatus,
    int LogsWritten);

public sealed record IpcEnvelope(
    string Id,
    string Action,
    DateTimeOffset CreatedAt,
    string PayloadJson);

public sealed record IpcResponse(
    string RequestId,
    bool Success,
    string Message,
    string PayloadJson);

public sealed record RepairWorkflowStep(
    string Id,
    string Name,
    WorkflowStepKind Kind,
    string Description,
    string Command,
    bool RequiresConfirmation,
    bool CanRollback);

public sealed record RepairWorkflowDefinition(
    string Id,
    string Name,
    string Description,
    string RequiredPrivilege,
    IReadOnlyList<RepairWorkflowStep> Steps);

public sealed record RepairStepResult(
    string StepId,
    OperationStatus Status,
    string Output,
    DateTimeOffset CompletedAt);

public sealed record RepairWorkflowRun(
    string Id,
    string WorkflowId,
    OperationStatus Status,
    IReadOnlyList<RepairStepResult> Steps,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt);

public sealed record VisualPoint(DateTimeOffset Time, double Value, string Label);

public sealed record VisualSeries(string Name, string Unit, IReadOnlyList<VisualPoint> Points);

public sealed record HeatmapCell(string Row, string Column, double Intensity, string Tooltip);

public sealed record UpdatePlan(
    string CurrentVersion,
    string TargetVersion,
    UpdateChannel Channel,
    bool DeltaAvailable,
    bool VerificationRequired,
    bool RollbackAvailable,
    string Summary);

public sealed record IntegrityAttestation(
    string Component,
    bool HashValid,
    bool SignatureExpected,
    bool SignaturePresent,
    string Hash,
    string Message);

public sealed record IntegrationEndpoint(
    string Name,
    string LocalPath,
    bool Enabled,
    string Purpose);
