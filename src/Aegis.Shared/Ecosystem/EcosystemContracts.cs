namespace Aegis.Shared.Ecosystem;

public enum AegisModuleKind
{
    Optimizer,
    Troubleshooter,
    Network,
    Monitoring,
    Diagnostics,
    Repair,
    Launcher,
    FutureUtility
}

public enum AegisModuleState
{
    NotInstalled,
    Installed,
    Running,
    NeedsUpdate,
    Disabled,
    Error
}

public enum AegisTelemetryKind
{
    Performance,
    Error,
    DeviceState,
    Optimization,
    Thermal,
    Battery,
    Network,
    Service,
    Driver,
    Startup
}

public enum AegisTaskPriority
{
    Low,
    Normal,
    High,
    Critical
}

public enum AegisTaskStatus
{
    Queued,
    WaitingForCondition,
    Running,
    Completed,
    Failed,
    RolledBack,
    Cancelled
}

public enum AegisPluginKind
{
    Monitoring,
    Cleanup,
    Repair,
    HardwareDiagnostics,
    Theme,
    AutomationPack
}

public enum AegisReportKind
{
    Pdf,
    Technician,
    GamingReadiness,
    Stability,
    MaintenanceHistory
}

public enum AegisGraphNodeKind
{
    Process,
    Service,
    Driver,
    ScheduledTask,
    StartupEntry,
    HardwareDevice,
    InstalledSoftware,
    EventLogError,
    Module,
    SystemArea
}

public enum AegisGraphEdgeKind
{
    Owns,
    DependsOn,
    LaunchedBy,
    WritesEvent,
    UsesDriver,
    RunsOnDevice,
    InstalledBy,
    Triggers,
    CorrelatesWith
}

public enum AegisDiagnosticEventKind
{
    ServiceCrash,
    ApplicationHang,
    ThermalSpike,
    DiskSaturation,
    MemoryLeak,
    NetworkInstability,
    DriverFailure
}

public enum AegisHealthProfileKind
{
    GamingStability,
    StreamingReadiness,
    DeveloperWorkstation,
    OfficeWorkstation,
    LowEndHardware,
    LaptopBattery
}

public enum AegisRecoveryCheckpointKind
{
    RecommendationPreview,
    Optimization,
    RepairWorkflow,
    ProfileSwitch,
    FailedOptimizationRecovery,
    SafeRecoveryMode
}

public enum AegisSystemStateArea
{
    SystemHealth,
    Stability,
    Thermal,
    ResourcePressure,
    DriverState,
    SecurityPosture,
    StorageCondition,
    NetworkReliability
}

public enum AegisReliabilityScoreKind
{
    Stability,
    Gaming,
    StorageHealth,
    Security,
    Thermal,
    StartupEfficiency,
    NetworkReliability,
    OverallDeviceHealth
}

public enum AegisRepairStageKind
{
    ValidateIssue,
    IsolateCause,
    SimulateImpact,
    ExecuteSafely,
    VerifyResult,
    RollbackIfNeeded
}

public enum AegisAutomationActionKind
{
    Alert,
    CleanupRecommendation,
    StartupAuditSuggestion,
    DiagnosticPackage,
    RepairWorkflowSuggestion,
    MaintenanceCenterItem
}

public enum AegisDiagnosticBundleKind
{
    Support,
    Technician,
    Reliability,
    Gaming,
    Storage,
    Security
}

public enum AegisStorageFindingKind
{
    SsdWearIndicator,
    LargeForgottenFolder,
    DuplicateCandidate,
    ArchiveCandidate,
    GameStorageUsage,
    CacheGrowthPattern
}

public enum AegisRuntimeKind
{
    Driver,
    VisualCpp,
    DotNet,
    DirectX,
    Vulkan,
    OpenGl,
    GpuApi,
    RuntimeLibrary
}

public enum AegisMaintenanceItemKind
{
    Repair,
    Cleanup,
    Monitoring,
    Recommendation,
    Rollback,
    HealthHistory,
    DeviceInsight,
    DiagnosticBundle
}

public enum AegisRuntimeCapability
{
    Monitoring,
    Diagnostics,
    Automation,
    PluginManagement,
    Scheduling,
    EventRouting,
    PermissionsHandling,
    Logging,
    HealthScoring
}

public enum AegisRuntimeComponentState
{
    Offline,
    Starting,
    Online,
    Degraded,
    Blocked,
    RequiresElevation
}

public enum AegisEventKind
{
    MonitoringSignal,
    ThermalWarning,
    ResourcePressure,
    ModuleContext,
    AutomationRequested,
    NotificationRaised,
    RepairSuggested,
    SnapshotCreated,
    LearningUpdated,
    PluginMessage,
    SecurityBoundary
}

public enum AegisEventPriority
{
    Silent,
    Info,
    Warning,
    Critical
}

public enum AegisNotificationKind
{
    CriticalAlert,
    SilentRecommendation,
    MaintenanceReminder,
    LiveWarning,
    TimelineEvent,
    RepairSuggestion
}

public enum AegisAutomationStepKind
{
    EnableProfile,
    PauseBackgroundScans,
    SwitchPowerPlan,
    ReduceOverlays,
    LaunchMonitoringProfile,
    WaitForExit,
    RestoreState,
    GenerateDiagnosticPackage,
    NotifyUser
}

public enum AegisResourceDecisionKind
{
    RunNow,
    DelayMaintenance,
    PauseScans,
    ThrottleBackgroundWork,
    RecommendUserAction,
    CreateSnapshotFirst
}

public enum AegisSnapshotArea
{
    StartupState,
    Services,
    RunningProcesses,
    InstalledDrivers,
    OptimizationState
}

public enum AegisLearningOutcome
{
    FixWorked,
    FixFailed,
    RecommendationIgnored,
    AppCausedInstability,
    StartupEntryReenabled,
    UserRestoredChange
}

public enum AegisPluginSdkSurface
{
    Diagnostics,
    Monitoring,
    Cleanup,
    Repair,
    Visualization,
    Reporting,
    DeviceModel,
    Stability,
    HardwareIntegration
}

public enum AegisSecureBoundaryKind
{
    Ui,
    BackgroundService,
    ElevatedAction,
    Plugin,
    RepairOperation,
    Ipc,
    ValidationLayer,
    Sandbox
}

public enum AegisDeviceComponentKind
{
    Hardware,
    Driver,
    Service,
    Process,
    StartupEntry,
    Application,
    ScheduledTask,
    ThermalState,
    StorageState,
    NetworkState,
    SecurityState
}

public enum AegisAnalysisFindingKind
{
    LowOverheadMonitoring,
    BackgroundAnomaly,
    Trend,
    Degradation,
    PredictiveWarning
}

public enum AegisInsightKind
{
    BootRegression,
    MemoryPressure,
    StorageForecast,
    GamingDegradation,
    ThermalRisk,
    NetworkConstraint,
    SecurityDrift,
    RepairAlternate,
    General
}

public enum AegisStabilityEventKind
{
    AppCrash,
    Hang,
    DriverReset,
    EventViewerCritical,
    ServiceInstability,
    UnexpectedShutdown
}

public enum AegisAdvancedProfileKind
{
    Gaming,
    Streaming,
    EditingRendering,
    DevelopmentWorkstation,
    LaptopBatteryPreservation,
    LowResourceOptimization
}

public enum AegisEnvironmentSignalKind
{
    PowerSource,
    ThermalLoad,
    StoragePressure,
    NetworkLimit,
    ExternalDisplay,
    DockedMode
}

public enum AegisVisualizationSystemKind
{
    PerformanceTimeline,
    InteractiveGraph,
    DependencyTree,
    HealthMap,
    HistoricalComparison,
    ResourceFlow
}

public enum AegisRepairIntelligenceKind
{
    FailedRepairDetected,
    AlternateWorkflow,
    ResultValidation,
    RollbackPreserved
}

public enum AegisLocalAssistantKind
{
    RecommendationExplainer,
    DiagnosticSummary,
    RepairSuggestion,
    PlainEnglishTranslator
}

public enum AegisTechnicianPanelKind
{
    EventViewer,
    EtwTrace,
    ServiceDependencyMap,
    DriverInventory,
    RuntimeDiagnostics,
    AdvancedLogging
}

public enum AegisProfessionalPluginKind
{
    Monitoring,
    Diagnostic,
    Repair,
    Visualization,
    HardwareIntegration
}

public enum AegisPlatformLayerKind
{
    Ui,
    Core,
    Diagnostics,
    Monitoring,
    Automation,
    Repair,
    Plugins,
    Data
}

public enum AegisInternalMessageKind
{
    Command,
    Event,
    Query,
    StateSnapshot,
    ValidationResult,
    RepairRequest,
    PluginRegistration
}

public enum AegisServiceContractKind
{
    Runtime,
    Ipc,
    StateManagement,
    EventRouting,
    Monitoring,
    Diagnostics,
    Automation,
    Repair,
    Plugin,
    Data
}

public enum AegisReliabilityGuardKind
{
    CrashResilience,
    CorruptionResistance,
    FailedUpdateRecovery,
    PluginIsolation,
    Watchdog,
    StateValidation
}

public enum AegisMigrationStatus
{
    Pending,
    Applied,
    Failed,
    RolledBack
}

public enum AegisPerformancePolicyKind
{
    IdleCpuBudget,
    MemoryBudget,
    TelemetryBatching,
    BackgroundThrottling,
    SmartPollingInterval
}

public enum AegisSecurityControlKind
{
    ElevatedOperationBoundary,
    MonitoringBoundary,
    PluginExecutionBoundary,
    UserInterfaceBoundary,
    PermissionValidation,
    SignedPluginSupport,
    IntegrityCheck,
    SandboxExecution
}

public enum AegisTestScenarioKind
{
    Unit,
    Integration,
    FailureSimulation,
    Rollback,
    RepairValidation,
    PerformanceRegression
}

public enum AegisDocumentationKind
{
    Architecture,
    PluginSdk,
    RepairWorkflow,
    Troubleshooting,
    UserGuide
}

public enum AegisReleaseChannelKind
{
    Canary,
    Beta,
    Stable,
    LongTerm
}

public enum AegisWorkloadKind
{
    Idle,
    Gaming,
    Streaming,
    VideoEditing,
    Development,
    VirtualMachine,
    BatterySaving,
    Rendering,
    Office,
    Unknown
}

public enum AegisMaintenanceDecisionKind
{
    RunSafeScan,
    QueueOvernight,
    DelayForWorkload,
    PauseDiagnostics,
    RemindOnly,
    RequireUserApproval
}

public enum AegisOptimizationAdaptationKind
{
    HardwareClass,
    UsageHistory,
    ThermalCondition,
    StoragePressure,
    PowerState,
    WorkloadProfile
}

public enum AegisBehaviorSignalKind
{
    AppLaunchFrequency,
    ResourceSpike,
    BootHabit,
    IdlePeriod,
    CrashCorrelation,
    BackgroundActivity
}

public enum AegisRootCauseEvidenceKind
{
    Log,
    DriverChange,
    WindowsUpdate,
    AppInstall,
    ThermalEvent,
    Crash,
    ServiceFailure,
    WorkloadShift
}

public enum AegisAutomationStudioNodeKind
{
    Condition,
    Action,
    Delay,
    Confirmation,
    RollbackCheckpoint,
    Export
}

public enum AegisDeviceAgingKind
{
    SsdWear,
    ThermalDegradation,
    StartupSlowdown,
    BatteryWear,
    MemoryPressureGrowth,
    DriverInstability
}

public enum AegisPriorityKind
{
    HighestImpact,
    UrgentRisk,
    EffectiveOptimization,
    LikelyInstabilityCause
}

public enum AegisTechnicianArtifactKind
{
    DiagnosticBundle,
    RepairScript,
    TimelineExport,
    PerformanceCapture,
    ServiceDependencyGraph,
    HardwareSnapshot
}

public enum AegisEcosystemSignalKind
{
    Optimizer,
    Troubleshooter,
    Monitoring,
    NetworkDiagnostics,
    FutureUtility
}

public enum AegisOfflineCapabilityKind
{
    LocalAi,
    LocalDiagnostics,
    LocalStorage,
    OfflineReports,
    NoCloudRequired
}

public sealed record AegisModuleManifest(
    string Id,
    string Name,
    AegisModuleKind Kind,
    string Version,
    string ExecutablePath,
    string ServiceName,
    bool SupportsService,
    bool SupportsPortableMode,
    bool SupportsOfflineMode,
    IReadOnlyList<string> Capabilities);

public sealed record AegisModuleRuntimeState(
    string ModuleId,
    AegisModuleState State,
    DateTimeOffset LastSeen,
    string Version,
    string Status,
    int HealthScore);

public sealed record AegisTelemetryRecord(
    string Id,
    DateTimeOffset CreatedAt,
    AegisTelemetryKind Kind,
    string SourceModuleId,
    string Metric,
    double Value,
    string Unit,
    IReadOnlyDictionary<string, string> Tags);

public sealed record AegisHealthSignal(
    string Area,
    string Summary,
    int ScoreImpact,
    string Evidence,
    string Recommendation,
    bool Predictive);

public sealed record AegisUnifiedHealthReport(
    DateTimeOffset CreatedAt,
    int OverallScore,
    IReadOnlyList<AegisHealthSignal> Signals,
    IReadOnlyList<string> CrossSystemRecommendations,
    IReadOnlyList<string> PredictiveWarnings);

public sealed record AegisTaskCondition(string Signal, string Operator, double Threshold);

public sealed record AegisTaskDefinition(
    string Id,
    string Name,
    string ModuleId,
    string Action,
    AegisTaskPriority Priority,
    IReadOnlyList<AegisTaskCondition> Conditions,
    bool RequiresRollbackCheckpoint,
    bool RequiresConfirmation,
    string Schedule);

public sealed record AegisTaskExecution(
    string Id,
    string TaskId,
    AegisTaskStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    string Log,
    string RollbackCheckpointId);

public sealed record AegisPluginManifest(
    string Id,
    string Name,
    AegisPluginKind Kind,
    string Version,
    string Publisher,
    string EntryPoint,
    bool RequiresElevation,
    bool RunsIsolated,
    IReadOnlyList<string> Permissions);

public sealed record AegisMarketplaceEntry(
    AegisPluginManifest Manifest,
    string Description,
    string LocalPackagePath,
    bool Installed,
    bool Trusted);

public sealed record AegisRescueTool(
    string Id,
    string Name,
    string Description,
    bool SafeModeCompatible,
    bool PortableCompatible,
    bool EmergencyRepair,
    string LaunchCommand);

public sealed record AegisCloudOptionalSettings(
    bool EnableAccount,
    bool SyncSettings,
    bool SyncReports,
    bool RemoteNotifications,
    string AccountProvider,
    string LastSyncStatus);

public sealed record AegisHardwareDiagnosticFinding(
    string Area,
    string Status,
    string Evidence,
    string Guidance,
    int SeverityScore);

public sealed record AegisReportRequest(
    AegisReportKind Kind,
    string Title,
    string OutputDirectory,
    IReadOnlyDictionary<string, string> Metadata);

public sealed record AegisReportArtifact(
    AegisReportKind Kind,
    string Path,
    DateTimeOffset CreatedAt,
    string Summary);

public sealed record AegisGraphNode(
    string Id,
    string Label,
    AegisGraphNodeKind Kind,
    string Status,
    int RiskScore,
    IReadOnlyDictionary<string, string> Properties);

public sealed record AegisGraphEdge(
    string Id,
    string SourceId,
    string TargetId,
    AegisGraphEdgeKind Kind,
    string Evidence,
    int ConfidenceScore);

public sealed record AegisKnowledgeGraph(
    DateTimeOffset CreatedAt,
    IReadOnlyList<AegisGraphNode> Nodes,
    IReadOnlyList<AegisGraphEdge> Edges,
    IReadOnlyList<string> Insights);

public sealed record AegisRootCauseChain(
    string Id,
    string Title,
    string Summary,
    string RootCause,
    string Evidence,
    string SuggestedAction,
    int ImpactScore,
    string Confidence,
    bool RequiresConfirmation,
    bool Reversible,
    IReadOnlyList<string> RelatedNodeIds);

public sealed record AegisDiagnosticWorkflowStep(
    int Order,
    string Name,
    string Purpose,
    string EvidenceSource,
    string Result,
    string SuggestedAction,
    bool RequiresElevation,
    bool RequiresConfirmation);

public sealed record AegisDiagnosticWorkflow(
    string Id,
    string Problem,
    string Summary,
    AegisHealthProfileKind Profile,
    IReadOnlyList<AegisDiagnosticWorkflowStep> Steps,
    string Outcome,
    int ConfidenceScore);

public sealed record AegisAssistedRecommendation(
    string Id,
    string Title,
    string PlainEnglishSummary,
    string WhyItMatters,
    string SuggestedFix,
    string Category,
    string Priority,
    string RiskLevel,
    bool Reversible,
    bool RequiresConfirmation,
    int ImpactScore,
    string SourceChainId,
    bool Ignored);

public sealed record AegisRealtimeEvent(
    string Id,
    DateTimeOffset OccurredAt,
    AegisDiagnosticEventKind Kind,
    string Source,
    string Summary,
    string Severity,
    string Evidence,
    string SuggestedAction,
    bool Acknowledged);

public sealed record AegisHealthProfile(
    AegisHealthProfileKind Kind,
    string Name,
    string Description,
    IReadOnlyDictionary<string, double> Weights,
    IReadOnlyList<string> FocusAreas,
    IReadOnlyList<string> SafeActions);

public sealed record AegisOptimizationProjection(
    string Id,
    string Title,
    string Before,
    string After,
    string EstimatedImpact,
    string Confidence,
    string RiskLevel,
    bool RequiresConfirmation,
    IReadOnlyList<string> Assumptions);

public sealed record AegisPerformanceBaseline(
    string Metric,
    double NormalValue,
    string Unit,
    double WarningDeviationPercent,
    double CriticalDeviationPercent,
    DateTimeOffset LastUpdated);

public sealed record AegisAnomaly(
    string Metric,
    double CurrentValue,
    double BaselineValue,
    string Unit,
    string Severity,
    string Explanation,
    string SuggestedAction);

public sealed record AegisRecoveryCheckpoint(
    string Id,
    DateTimeOffset CreatedAt,
    string Name,
    AegisRecoveryCheckpointKind Kind,
    string Scope,
    string SnapshotPath,
    bool SafeModeCompatible,
    string Status);

public sealed record AegisRollbackChain(
    string Id,
    string Name,
    IReadOnlyList<string> CheckpointIds,
    string Trigger,
    string PlannedRollback,
    string Verification,
    string Status);

public sealed record AegisVisualizationArtifact(
    string Id,
    string Title,
    string Kind,
    string Summary,
    IReadOnlyList<string> Nodes,
    IReadOnlyList<string> Edges,
    IReadOnlyDictionary<string, double> Series);

public sealed record AegisReliabilityScore(
    AegisReliabilityScoreKind Kind,
    int Score,
    double Weight,
    string Evidence,
    string Trend,
    string PreventionFocus);

public sealed record AegisSystemStateAreaStatus(
    AegisSystemStateArea Area,
    int Score,
    string Status,
    string Evidence,
    string Trend,
    string SuggestedAction);

public sealed record AegisSystemStateSnapshot(
    string Id,
    DateTimeOffset CreatedAt,
    int OverallDeviceHealth,
    IReadOnlyList<AegisReliabilityScore> Scores,
    IReadOnlyList<AegisSystemStateAreaStatus> Areas,
    IReadOnlyList<string> ActiveRisks,
    IReadOnlyList<string> PreventionPriorities);

public sealed record AegisReliabilityPattern(
    string Id,
    string Title,
    string Category,
    string Evidence,
    IReadOnlyList<string> LeadingIndicators,
    string PreventionAction,
    int RiskScore,
    string Confidence);

public sealed record AegisLayeredRepairStage(
    int Order,
    AegisRepairStageKind Stage,
    string Purpose,
    string Simulation,
    string SafeExecution,
    string Verification,
    string Rollback,
    string Status);

public sealed record AegisLayeredRepairFlow(
    string Id,
    string Name,
    string Issue,
    IReadOnlyList<AegisLayeredRepairStage> Stages,
    bool RequiresAdministrator,
    bool RequiresConfirmation,
    string RollbackPlan,
    IReadOnlyList<string> SafetyNotes);

public sealed record AegisLocalAutomationRule(
    string Id,
    string Name,
    string TriggerMetric,
    string Operator,
    double Threshold,
    AegisAutomationActionKind Action,
    AegisTaskPriority Priority,
    bool Enabled,
    bool RequiresConfirmation,
    DateTimeOffset LastEvaluated,
    string LastResult);

public sealed record AegisDiagnosticBundleManifest(
    string Id,
    DateTimeOffset CreatedAt,
    AegisDiagnosticBundleKind Kind,
    string Name,
    string OutputPath,
    IReadOnlyList<string> IncludedArtifacts,
    bool ContainsPersonalData,
    bool EncryptionReady,
    string Summary);

public sealed record AegisDeviceAwarenessProfile(
    string DeviceId,
    string DeviceName,
    string Role,
    bool LocalOnly,
    int OverallHealth,
    string LastSeen,
    IReadOnlyList<string> SharedPresets,
    IReadOnlyList<string> ComparisonNotes);

public sealed record AegisStorageIntelligenceFinding(
    string Id,
    AegisStorageFindingKind Kind,
    string Target,
    string Evidence,
    long EstimatedBytes,
    string RiskLevel,
    bool SafeToAutoDelete,
    string Recommendation);

public sealed record AegisRuntimeEnvironmentItem(
    string Id,
    AegisRuntimeKind Kind,
    string Name,
    string Version,
    string Status,
    string Evidence,
    string Guidance);

public sealed record AegisMaintenanceCenterItem(
    string Id,
    AegisMaintenanceItemKind Kind,
    string Title,
    string Status,
    string Evidence,
    string NextAction,
    bool RequiresConfirmation,
    int PriorityScore);

public sealed record AegisRuntimeComponentStatus(
    AegisRuntimeCapability Capability,
    AegisRuntimeComponentState State,
    string Owner,
    string Evidence,
    string Boundary,
    DateTimeOffset LastHeartbeat);

public sealed record AegisRuntimeCoreStatus(
    string RuntimeId,
    DateTimeOffset CreatedAt,
    string Version,
    AegisRuntimeComponentState OverallState,
    int HealthScore,
    IReadOnlyList<AegisRuntimeComponentStatus> Components,
    IReadOnlyList<string> ConnectedModules,
    IReadOnlyList<string> RequiredBoundaries);

public sealed record AegisEventEnvelope(
    string Id,
    DateTimeOffset PublishedAt,
    AegisEventKind Kind,
    AegisEventPriority Priority,
    string SourceModule,
    string Topic,
    string Summary,
    IReadOnlyDictionary<string, string> Payload,
    bool RequiresAcknowledgement);

public sealed record AegisEventSubscription(
    string Id,
    string SubscriberModule,
    string TopicFilter,
    AegisEventPriority MinimumPriority,
    string Action,
    bool Enabled);

public sealed record AegisCrossModuleInsight(
    string Id,
    string Title,
    string Summary,
    IReadOnlyList<string> SourceModules,
    IReadOnlyList<string> Evidence,
    string LikelyRootCause,
    string SuggestedCoordination,
    int ConfidenceScore);

public sealed record AegisNotificationItem(
    string Id,
    DateTimeOffset CreatedAt,
    AegisNotificationKind Kind,
    AegisEventPriority Priority,
    string Title,
    string Message,
    string SourceEventId,
    DateTimeOffset? SnoozedUntil,
    bool Ignored,
    string SuggestedAction);

public sealed record AegisSnoozeRule(
    string Id,
    string Topic,
    TimeSpan Duration,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool LearnIgnore);

public sealed record AegisAdvancedAutomationStep(
    int Order,
    AegisAutomationStepKind Kind,
    string Name,
    string TargetModule,
    string Preview,
    bool RequiresConfirmation,
    bool RequiresRollbackCheckpoint);

public sealed record AegisAdvancedAutomationWorkflow(
    string Id,
    string Name,
    string Trigger,
    IReadOnlyList<AegisAdvancedAutomationStep> Steps,
    bool Enabled,
    bool Reversible,
    string SafetyModel,
    string LastResult);

public sealed record AegisResourceOrchestrationDecision(
    string Id,
    DateTimeOffset CreatedAt,
    AegisResourceDecisionKind Kind,
    string Reason,
    string AffectedModule,
    string RecommendedTiming,
    int ConfidenceScore,
    bool RequiresUserApproval);

public sealed record AegisSystemSnapshot(
    string Id,
    DateTimeOffset CreatedAt,
    IReadOnlyList<AegisSnapshotArea> Areas,
    IReadOnlyDictionary<string, string> StartupState,
    IReadOnlyDictionary<string, string> Services,
    IReadOnlyDictionary<string, string> RunningProcesses,
    IReadOnlyDictionary<string, string> InstalledDrivers,
    IReadOnlyDictionary<string, string> OptimizationState);

public sealed record AegisSnapshotDiff(
    string Id,
    string PreviousSnapshotId,
    string CurrentSnapshotId,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Removed,
    IReadOnlyList<string> Changed,
    string DriftSummary);

public sealed record AegisReliabilityLearningRecord(
    string Id,
    DateTimeOffset CreatedAt,
    AegisLearningOutcome Outcome,
    string Subject,
    string Evidence,
    string Adaptation,
    int Weight);

public sealed record AegisPluginSdkContract(
    string Id,
    AegisPluginSdkSurface Surface,
    string ApiName,
    string Version,
    IReadOnlyList<string> InputContracts,
    IReadOnlyList<string> OutputContracts,
    IReadOnlyList<string> RequiredPermissions,
    bool RequiresIsolation);

public sealed record AegisSecureBoundary(
    string Id,
    AegisSecureBoundaryKind Kind,
    string Owner,
    string AllowedOperations,
    string Validation,
    bool RequiresElevation,
    bool Isolated);

public sealed record AegisCommandCenterSection(
    string Id,
    string Title,
    string Summary,
    string PrimaryMetric,
    string Status,
    string NextAction,
    int PriorityScore);

public sealed record AegisDeviceComponent(
    string Id,
    AegisDeviceComponentKind Kind,
    string Name,
    string Status,
    string Owner,
    int HealthScore,
    IReadOnlyList<string> Relationships,
    IReadOnlyDictionary<string, string> Properties);

public sealed record AegisUnifiedDeviceModel(
    string Id,
    DateTimeOffset CreatedAt,
    string DeviceName,
    string OperatingSystem,
    int HolisticHealthScore,
    IReadOnlyList<AegisDeviceComponent> Components,
    IReadOnlyList<string> ActiveConstraints,
    IReadOnlyList<string> TrustBoundaries);

public sealed record AegisContinuousAnalysisSignal(
    string Id,
    DateTimeOffset ObservedAt,
    AegisAnalysisFindingKind Kind,
    string Metric,
    string Summary,
    string Evidence,
    string Prediction,
    int SeverityScore,
    bool Passive);

public sealed record AegisDeviceInsight(
    string Id,
    DateTimeOffset CreatedAt,
    AegisInsightKind Kind,
    string Title,
    string PlainEnglish,
    string Evidence,
    string SuggestedAction,
    int ImpactScore,
    int ConfidenceScore,
    bool NoiseFiltered);

public sealed record AegisStabilityEvent(
    string Id,
    DateTimeOffset OccurredAt,
    AegisStabilityEventKind Kind,
    string Source,
    string Summary,
    string Evidence,
    int SeverityScore);

public sealed record AegisReliabilityHeatmapCell(
    string Area,
    string TimeBucket,
    int EventCount,
    int SeverityScore,
    string DominantFailure);

public sealed record AegisFailureCluster(
    string Id,
    string Title,
    IReadOnlyList<string> Sources,
    string Pattern,
    string LikelyCause,
    int ConfidenceScore);

public sealed record AegisStabilityAnalytics(
    DateTimeOffset CreatedAt,
    IReadOnlyList<AegisStabilityEvent> Events,
    IReadOnlyList<AegisReliabilityHeatmapCell> Heatmap,
    IReadOnlyList<AegisFailureCluster> Clusters,
    IReadOnlyList<string> TimelineSummaries);

public sealed record AegisAdvancedDeviceProfile(
    AegisAdvancedProfileKind Kind,
    string Name,
    string Purpose,
    IReadOnlyList<string> RecommendationBiases,
    IReadOnlyDictionary<string, double> MonitoringSensitivity,
    IReadOnlyList<string> AutomationBehavior,
    IReadOnlyList<string> EnvironmentalAdjustments);

public sealed record AegisEnvironmentSignal(
    string Id,
    DateTimeOffset ObservedAt,
    AegisEnvironmentSignalKind Kind,
    string Status,
    string Evidence,
    string BehaviorAdjustment,
    int ConfidenceScore);

public sealed record AegisVisualizationSystem(
    string Id,
    AegisVisualizationSystemKind Kind,
    string Title,
    string Summary,
    IReadOnlyList<string> DataSources,
    IReadOnlyDictionary<string, double> Series,
    string InteractionModel);

public sealed record AegisRepairIntelligenceItem(
    string Id,
    AegisRepairIntelligenceKind Kind,
    string RelatedRepair,
    string Finding,
    string SuggestedNextStep,
    bool RollbackPreserved,
    int ConfidenceScore);

public sealed record AegisLocalAssistantResponse(
    string Id,
    AegisLocalAssistantKind Kind,
    string Title,
    string Summary,
    string PlainEnglish,
    IReadOnlyList<string> SourceIds,
    bool LocalOnly);

public sealed record AegisTechnicianPanel(
    string Id,
    AegisTechnicianPanelKind Kind,
    string Title,
    string Description,
    IReadOnlyList<string> DataSources,
    string SafetyBoundary,
    bool RequiresElevation);

public sealed record AegisProfessionalPluginCapability(
    string Id,
    AegisProfessionalPluginKind Kind,
    string Name,
    string Contract,
    IReadOnlyList<string> RequiredPermissions,
    bool RequiresIsolation,
    string ValidationRule);

public sealed record AegisPlatformLayerDefinition(
    AegisPlatformLayerKind Kind,
    string ProjectName,
    string Responsibility,
    IReadOnlyList<string> Owns,
    IReadOnlyList<string> MustNotOwn,
    IReadOnlyList<string> AllowedDependencies);

public sealed record AegisInternalMessage(
    string Id,
    DateTimeOffset CreatedAt,
    AegisInternalMessageKind Kind,
    string SourceLayer,
    string TargetLayer,
    string Contract,
    IReadOnlyDictionary<string, string> Payload,
    bool RequiresAcknowledgement);

public sealed record AegisServiceContract(
    string Id,
    AegisServiceContractKind Kind,
    string Name,
    string OwnerLayer,
    IReadOnlyList<string> Inputs,
    IReadOnlyList<string> Outputs,
    IReadOnlyList<string> EventsPublished,
    IReadOnlyList<string> ValidationRules);

public sealed record AegisReliabilityGuard(
    string Id,
    AegisReliabilityGuardKind Kind,
    string Scope,
    string Strategy,
    string RecoveryAction,
    int ConfidenceScore,
    bool Enabled);

public sealed record AegisStateValidationResult(
    string Id,
    DateTimeOffset CreatedAt,
    string Store,
    bool IsValid,
    IReadOnlyList<string> Issues,
    string RepairSuggestion,
    bool RequiresRollback);

public sealed record AegisDataMigration(
    int Version,
    string Name,
    AegisMigrationStatus Status,
    DateTimeOffset AppliedAt,
    string Checksum,
    string Notes);

public sealed record AegisDataStoreDescriptor(
    string Name,
    string Provider,
    string Path,
    int SchemaVersion,
    IReadOnlyList<AegisDataMigration> Migrations,
    IReadOnlyList<string> Tables,
    string IntegrityStatus);

public sealed record AegisPerformancePolicy(
    string Id,
    AegisPerformancePolicyKind Kind,
    string Target,
    double Budget,
    string Unit,
    string Enforcement,
    string BackoffStrategy);

public sealed record AegisSecurityControl(
    string Id,
    AegisSecurityControlKind Kind,
    string Boundary,
    string Validation,
    bool RequiresSignature,
    bool RequiresElevation,
    string FailureMode);

public sealed record AegisTestScenario(
    string Id,
    AegisTestScenarioKind Kind,
    string Name,
    string TargetLayer,
    string Scenario,
    string ExpectedOutcome,
    bool Automated);

public sealed record AegisDocumentationTopic(
    string Id,
    AegisDocumentationKind Kind,
    string Title,
    string Path,
    string Audience,
    IReadOnlyList<string> Covers);

public sealed record AegisAccessibilityUxCheck(
    string Id,
    string Area,
    string Requirement,
    string Implementation,
    bool Complete);

public sealed record AegisReleaseInfrastructureItem(
    string Id,
    AegisReleaseChannelKind Channel,
    string Capability,
    string Implementation,
    bool RequiredForRelease);

public sealed record AegisWorkloadSignal(
    string Id,
    DateTimeOffset ObservedAt,
    AegisWorkloadKind Kind,
    string Name,
    string Evidence,
    bool IsActive,
    int ResourcePressureScore,
    string MonitoringAdjustment,
    string MaintenanceGuidance);

public sealed record AegisAutonomousMaintenanceDecision(
    string Id,
    DateTimeOffset CreatedAt,
    AegisMaintenanceDecisionKind Kind,
    string Title,
    string Reason,
    string ScheduledWindow,
    string WorkloadGuard,
    bool RequiresConfirmation,
    int ConfidenceScore);

public sealed record AegisDynamicOptimizationPlan(
    string Id,
    AegisOptimizationAdaptationKind Kind,
    string Target,
    string HardwareContext,
    string UsageContext,
    string RecommendedAdjustment,
    string SafetyBoundary,
    int ExpectedImpactScore,
    bool RequiresConfirmation);

public sealed record AegisBehaviorSignal(
    string Id,
    DateTimeOffset ObservedAt,
    AegisBehaviorSignalKind Kind,
    string Subject,
    double Value,
    string Unit,
    string Evidence);

public sealed record AegisBehaviorInsight(
    string Id,
    string Title,
    string PlainEnglish,
    string Prediction,
    string PersonalizedPlan,
    int ConfidenceScore,
    IReadOnlyList<string> SourceSignalIds);

public sealed record AegisAdvancedRootCauseCase(
    string Id,
    string Title,
    string ProbableCause,
    string PlainEnglishSummary,
    IReadOnlyList<AegisRootCauseEvidenceKind> EvidenceKinds,
    IReadOnlyList<string> CorrelatedSignals,
    string RecommendedNextStep,
    int ConfidenceScore,
    bool RequiresConfirmation);

public sealed record AegisAutomationStudioNode(
    string Id,
    AegisAutomationStudioNodeKind Kind,
    string Label,
    string Detail,
    bool RequiresConfirmation,
    bool RequiresRollbackCheckpoint);

public sealed record AegisAutomationStudioEdge(
    string Id,
    string SourceNodeId,
    string TargetNodeId,
    string Condition,
    string Preview);

public sealed record AegisAutomationStudioWorkflow(
    string Id,
    string Name,
    string TriggerSummary,
    IReadOnlyList<AegisAutomationStudioNode> Nodes,
    IReadOnlyList<AegisAutomationStudioEdge> Edges,
    bool Enabled,
    string SafetyModel);

public sealed record AegisDeviceAgingSignal(
    string Id,
    AegisDeviceAgingKind Kind,
    string Area,
    string Trend,
    string Evidence,
    string Forecast,
    string PreventativeAction,
    int RiskScore);

public sealed record AegisSmartPriorityItem(
    string Id,
    AegisPriorityKind Kind,
    string Title,
    string Source,
    string WhyRankedHere,
    string SuggestedAction,
    int PriorityScore,
    bool RequiresConfirmation);

public sealed record AegisTechnicianArtifact(
    string Id,
    DateTimeOffset CreatedAt,
    AegisTechnicianArtifactKind Kind,
    string Name,
    string LocalPath,
    string Contents,
    string SafetyBoundary,
    bool ContainsPersonalData);

public sealed record AegisUnifiedEcosystemSignal(
    string Id,
    DateTimeOffset CreatedAt,
    AegisEcosystemSignalKind Kind,
    string SourceModule,
    string Summary,
    string SharedContext,
    string CoordinatedAction,
    int ConfidenceScore);

public sealed record AegisOfflineCapabilityStatus(
    string Id,
    AegisOfflineCapabilityKind Kind,
    string Capability,
    string Implementation,
    bool AvailableOffline,
    string CloudDependency,
    string Validation);
