using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Aegis.Automation;
using Aegis.Core.Api;
using Aegis.Core.Analysis;
using Aegis.Core.Architecture;
using Aegis.Core.Automation;
using Aegis.Core.Assistants;
using Aegis.Core.Baselines;
using Aegis.Core.Behavior;
using Aegis.Core.Cloud;
using Aegis.Core.CommandCenter;
using Aegis.Core.Devices;
using Aegis.Core.Diagnostics;
using Aegis.Core.Environmental;
using Aegis.Core.EventBus;
using Aegis.Core.Events;
using Aegis.Core.Graph;
using Aegis.Core.Intelligence;
using Aegis.Core.Insights;
using Aegis.Core.Launcher;
using Aegis.Core.Learning;
using Aegis.Core.Maintenance;
using Aegis.Core.Notifications;
using Aegis.Core.Offline;
using Aegis.Core.Orchestration;
using Aegis.Core.Optimization;
using Aegis.Core.PluginSdk;
using Aegis.Core.Profiles;
using Aegis.Core.Recommendations;
using Aegis.Core.Reports;
using Aegis.Core.Recovery;
using Aegis.Core.Reliability;
using Aegis.Core.Rescue;
using Aegis.Core.Runtime;
using Aegis.Core.RuntimeCore;
using Aegis.Core.Scheduler;
using Aegis.Core.Security;
using Aegis.Core.Simulation;
using Aegis.Core.Snapshots;
using Aegis.Core.Stability;
using Aegis.Core.Storage;
using Aegis.Core.Technician;
using Aegis.Core.Telemetry;
using Aegis.Core.Visualization;
using Aegis.Core.Workflows;
using Aegis.Data;
using Aegis.Diagnostics;
using Aegis.Diagnostics.Hardware;
using Aegis.Monitoring;
using Aegis.Plugins.Marketplace;
using Aegis.Repair;
using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;
using Aegis.UI.DesignSystem;

namespace Aegis.Launcher;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new LauncherViewModel();
    }
}

public sealed class LauncherViewModel : INotifyPropertyChanged
{
    private readonly AegisPaths _paths = new();
    private readonly JsonFileStore _store = new();
    private readonly AegisModuleRegistry _modules;
    private readonly UnifiedTelemetryEngine _telemetry;
    private readonly DeviceIntelligenceLayer _intelligence = new();
    private readonly CorrelationEngine _correlation = new();
    private readonly SystemKnowledgeGraphService _knowledgeGraph = new();
    private readonly DiagnosticWorkflowEngine _workflowEngine = new();
    private readonly HealthProfileService _profiles = new();
    private readonly OptimizationSimulationEngine _simulation = new();
    private readonly AdvancedVisualizationService _visualization = new();
    private readonly ReliabilityEngineeringEngine _reliabilityEngineering = new();
    private readonly AdvancedRepairIntelligenceEngine _repairIntelligence = new();
    private readonly AdvancedStorageIntelligenceService _storageIntelligence = new();
    private readonly DriverRuntimeEnvironmentMapper _runtimeMapper = new();
    private readonly MaintenanceCenterService _maintenanceCenter = new();
    private readonly InternalTaskScheduler _scheduler;
    private readonly PortableRescueModeService _rescue;
    private readonly CloudOptionalService _cloud;
    private readonly PluginMarketplace _marketplace;
    private readonly AdvancedHardwareDiagnosticsEngine _hardware = new();
    private readonly ProfessionalReportingService _reports = new();
    private readonly AssistedRecommendationEngine _recommendations;
    private readonly RealtimeEventPipeline _events;
    private readonly PerformanceBaselineService _baselines;
    private readonly DeviceRecoveryService _recovery;
    private readonly UnifiedSystemStateEngine _systemState;
    private readonly LocalRulesAutomationEngine _automationRules;
    private readonly SecureDiagnosticBundleService _diagnosticBundles;
    private readonly MultiDeviceAwarenessService _deviceAwareness;
    private readonly AegisRuntimeCore _runtimeCore;
    private readonly AegisEventBus _eventBus;
    private readonly NotificationCenterService _notificationCenter;
    private readonly CrossModuleIntelligenceEngine _crossModule = new();
    private readonly AdvancedAutomationWorkflowEngine _advancedWorkflows;
    private readonly ResourceOrchestrationEngine _orchestration = new();
    private readonly SystemSnapshotService _snapshots;
    private readonly ReliabilityLearningEngine _learning;
    private readonly PluginSdkRegistryService _pluginSdk;
    private readonly SecureArchitectureBoundaryService _secureBoundaries = new();
    private readonly CommandCenterService _commandCenter = new();
    private readonly UnifiedDeviceModelService _deviceModel;
    private readonly EnvironmentalAwarenessService _environmentalAwareness;
    private readonly ContinuousSystemAnalysisEngine _continuousAnalysis;
    private readonly InsightEngine _insightEngine;
    private readonly StabilityAnalyticsEngine _stabilityAnalytics;
    private readonly AdvancedDeviceProfileService _advancedDeviceProfiles;
    private readonly AdvancedVisualizationSystemService _visualSystems;
    private readonly RecoveryRepairIntelligenceService _recoveryRepairIntelligence;
    private readonly LocalAiAssistantService _localAssistant;
    private readonly DeveloperTechnicianModeService _technicianMode;
    private readonly ProfessionalPluginEcosystemService _professionalPluginEcosystem;
    private readonly PlatformArchitectureService _architecture;
    private readonly InternalApiGateway _apiGateway;
    private readonly PlatformReliabilityHardeningService _platformReliability;
    private readonly PlatformDataStore _dataStore;
    private readonly PerformancePolicyService _performancePolicies;
    private readonly MaintenanceOrchestrationPolicyService _maintenancePolicy;
    private readonly RepairValidationPolicyService _repairPolicy;
    private readonly PlatformSecurityBoundaryService _platformSecurity;
    private readonly DocumentationIndexService _documentationIndex;
    private readonly PlatformTestCatalogService _testCatalog;
    private readonly AccessibilityUxAuditService _uxAudit;
    private readonly ReleaseInfrastructureService _releaseInfrastructure;
    private readonly WorkloadAwarenessService _workloadAwareness;
    private readonly AutonomousMaintenanceEngine _autonomousMaintenance;
    private readonly SystemBehaviorEngine _behaviorEngine;
    private readonly DynamicOptimizationLayer _dynamicOptimization;
    private readonly AdvancedRootCauseAnalysisService _advancedRootCause;
    private readonly AutomationStudioService _automationStudio;
    private readonly LongTermDeviceHealthModel _deviceHealthModel;
    private readonly SmartPrioritizationService _smartPrioritization;
    private readonly AdvancedTechnicianToolingService _advancedTechnicianTooling;
    private readonly UnifiedMultiToolIntelligenceService _multiToolIntelligence;
    private readonly OfflineCapabilityService _offlineCapability;
    private ModuleRow? _selectedModule;
    private string _status = "Loading Aegis modules...";
    private string _scoreDetail = "Unified health score pending";
    private string _schedulerDetail = "Scheduler state pending";
    private string _cloudState = "Offline";
    private string _correlationDetail = "Correlation engine pending";
    private string _eventDetail = "Event pipeline pending";
    private string _recoveryDetail = "Recovery model pending";
    private string _reliabilityDetail = "Reliability state pending";
    private string _maintenanceDetail = "Maintenance Center pending";
    private string _runtimeDetail = "Runtime core pending";
    private string _notificationDetail = "Alert center pending";
    private string _snapshotDetail = "Snapshots pending";
    private string _deviceModelDetail = "Device model pending";
    private string _insightDetail = "Passive intelligence pending";
    private string _stabilityDetail = "Stability analytics pending";
    private string _architectureDetail = "Architecture hardening pending";
    private string _dataDetail = "Data layer pending";
    private string _releaseDetail = "Release infrastructure pending";
    private string _autonomyDetail = "Autonomous operations pending";
    private string _workloadDetail = "Workload awareness pending";
    private string _behaviorDetail = "Behavior model pending";
    private string _priorityDetail = "Prioritization pending";
    private string _offlineDetail = "Offline capability pending";
    private AegisUnifiedHealthReport _lastReport = new(DateTimeOffset.Now, 100, [], [], []);
    private AegisSystemStateSnapshot _lastSystemState = new("pending", DateTimeOffset.Now, 100, [], [], [], []);
    private IReadOnlyList<AegisReliabilityPattern> _lastReliabilityPatterns = [];
    private IReadOnlyList<AegisRealtimeEvent> _lastEvents = [];
    private IReadOnlyList<AegisStorageIntelligenceFinding> _lastStorageFindings = [];
    private IReadOnlyList<AegisRuntimeEnvironmentItem> _lastRuntimeItems = [];

    public LauncherViewModel()
    {
        _modules = new AegisModuleRegistry(_paths, _store);
        _telemetry = new UnifiedTelemetryEngine(_paths, _store);
        _scheduler = new InternalTaskScheduler(_paths, _store);
        _rescue = new PortableRescueModeService(_paths, _store);
        _cloud = new CloudOptionalService(_paths, _store);
        _marketplace = new PluginMarketplace(_paths, _store);
        _recommendations = new AssistedRecommendationEngine(_paths, _store);
        _events = new RealtimeEventPipeline(_paths, _store);
        _baselines = new PerformanceBaselineService(_paths, _store);
        _recovery = new DeviceRecoveryService(_paths, _store);
        _systemState = new UnifiedSystemStateEngine(_paths, _store);
        _automationRules = new LocalRulesAutomationEngine(_paths, _store);
        _diagnosticBundles = new SecureDiagnosticBundleService(_paths, _store);
        _deviceAwareness = new MultiDeviceAwarenessService(_paths, _store);
        _runtimeCore = new AegisRuntimeCore(_paths, _store);
        _eventBus = new AegisEventBus(_paths, _store);
        _notificationCenter = new NotificationCenterService(_paths, _store);
        _advancedWorkflows = new AdvancedAutomationWorkflowEngine(_paths, _store);
        _snapshots = new SystemSnapshotService(_paths, _store);
        _learning = new ReliabilityLearningEngine(_paths, _store);
        _pluginSdk = new PluginSdkRegistryService(_paths, _store);
        _deviceModel = new UnifiedDeviceModelService(_paths, _store);
        _environmentalAwareness = new EnvironmentalAwarenessService(_paths, _store);
        _continuousAnalysis = new ContinuousSystemAnalysisEngine(_paths, _store);
        _insightEngine = new InsightEngine(_paths, _store);
        _stabilityAnalytics = new StabilityAnalyticsEngine(_paths, _store);
        _advancedDeviceProfiles = new AdvancedDeviceProfileService(_paths, _store);
        _visualSystems = new AdvancedVisualizationSystemService(_paths, _store);
        _recoveryRepairIntelligence = new RecoveryRepairIntelligenceService(_paths, _store);
        _localAssistant = new LocalAiAssistantService(_paths, _store);
        _technicianMode = new DeveloperTechnicianModeService(_paths, _store);
        _professionalPluginEcosystem = new ProfessionalPluginEcosystemService(_paths, _store);
        _architecture = new PlatformArchitectureService(_paths, _store);
        _apiGateway = new InternalApiGateway(_paths, _store);
        _platformReliability = new PlatformReliabilityHardeningService(_paths, _store);
        _dataStore = new PlatformDataStore(_paths);
        _performancePolicies = new PerformancePolicyService(_paths, _store);
        _maintenancePolicy = new MaintenanceOrchestrationPolicyService(_paths, _store);
        _repairPolicy = new RepairValidationPolicyService(_paths, _store);
        _platformSecurity = new PlatformSecurityBoundaryService(_paths, _store);
        _documentationIndex = new DocumentationIndexService(_paths, _store);
        _testCatalog = new PlatformTestCatalogService(_paths, _store);
        _uxAudit = new AccessibilityUxAuditService(_paths, _store);
        _releaseInfrastructure = new ReleaseInfrastructureService(_paths, _store);
        _workloadAwareness = new WorkloadAwarenessService(_paths, _store);
        _autonomousMaintenance = new AutonomousMaintenanceEngine(_paths, _store);
        _behaviorEngine = new SystemBehaviorEngine(_paths, _store);
        _dynamicOptimization = new DynamicOptimizationLayer(_paths, _store);
        _advancedRootCause = new AdvancedRootCauseAnalysisService(_paths, _store);
        _automationStudio = new AutomationStudioService(_paths, _store);
        _deviceHealthModel = new LongTermDeviceHealthModel(_paths, _store);
        _smartPrioritization = new SmartPrioritizationService(_paths, _store);
        _advancedTechnicianTooling = new AdvancedTechnicianToolingService(_paths, _store);
        _multiToolIntelligence = new UnifiedMultiToolIntelligenceService(_paths, _store);
        _offlineCapability = new OfflineCapabilityService(_paths, _store);

        RefreshCommand = new LauncherCommand(async () => await RefreshAsync());
        LaunchSelectedCommand = new LauncherCommand(LaunchSelected);
        GenerateReportCommand = new LauncherCommand(async () => await GenerateReportAsync());
        GenerateDiagnosticBundleCommand = new LauncherCommand(async () => await GenerateDiagnosticBundleAsync());
        _ = RefreshAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<ModuleRow> Modules { get; } = [];
    public ObservableCollection<AegisHealthSignal> HealthSignals { get; } = [];
    public ObservableCollection<AegisTaskDefinition> Tasks { get; } = [];
    public ObservableCollection<AegisTaskExecution> TaskExecutions { get; } = [];
    public ObservableCollection<MarketplaceRow> Marketplace { get; } = [];
    public ObservableCollection<AegisRescueTool> RescueTools { get; } = [];
    public ObservableCollection<AegisHardwareDiagnosticFinding> HardwareFindings { get; } = [];
    public ObservableCollection<AegisRootCauseChain> RootCauseChains { get; } = [];
    public ObservableCollection<AegisGraphNode> KnowledgeNodes { get; } = [];
    public ObservableCollection<AegisGraphEdge> KnowledgeEdges { get; } = [];
    public ObservableCollection<AegisDiagnosticWorkflow> DiagnosticWorkflows { get; } = [];
    public ObservableCollection<WorkflowStepRow> WorkflowSteps { get; } = [];
    public ObservableCollection<AegisAssistedRecommendation> AssistedRecommendations { get; } = [];
    public ObservableCollection<AegisRealtimeEvent> RealtimeEvents { get; } = [];
    public ObservableCollection<ProfileRow> HealthProfiles { get; } = [];
    public ObservableCollection<AegisOptimizationProjection> OptimizationProjections { get; } = [];
    public ObservableCollection<AegisPerformanceBaseline> PerformanceBaselines { get; } = [];
    public ObservableCollection<AegisAnomaly> BaselineAnomalies { get; } = [];
    public ObservableCollection<AegisRecoveryCheckpoint> RecoveryCheckpoints { get; } = [];
    public ObservableCollection<AegisRollbackChain> RollbackChains { get; } = [];
    public ObservableCollection<VisualizationRow> Visualizations { get; } = [];
    public ObservableCollection<AegisReliabilityScore> ReliabilityScores { get; } = [];
    public ObservableCollection<AegisSystemStateAreaStatus> SystemStateAreas { get; } = [];
    public ObservableCollection<AegisReliabilityPattern> ReliabilityPatterns { get; } = [];
    public ObservableCollection<AegisLayeredRepairFlow> RepairFlows { get; } = [];
    public ObservableCollection<RepairStageRow> RepairStages { get; } = [];
    public ObservableCollection<AegisLocalAutomationRule> AutomationRules { get; } = [];
    public ObservableCollection<AegisDiagnosticBundleManifest> DiagnosticBundles { get; } = [];
    public ObservableCollection<DeviceProfileRow> DeviceProfiles { get; } = [];
    public ObservableCollection<AegisStorageIntelligenceFinding> StorageFindings { get; } = [];
    public ObservableCollection<AegisRuntimeEnvironmentItem> RuntimeItems { get; } = [];
    public ObservableCollection<AegisMaintenanceCenterItem> MaintenanceItems { get; } = [];
    public ObservableCollection<AegisRuntimeComponentStatus> RuntimeComponents { get; } = [];
    public ObservableCollection<AegisEventEnvelope> EventBusEvents { get; } = [];
    public ObservableCollection<AegisEventSubscription> EventSubscriptions { get; } = [];
    public ObservableCollection<AegisCrossModuleInsight> CrossModuleInsights { get; } = [];
    public ObservableCollection<AegisNotificationItem> Notifications { get; } = [];
    public ObservableCollection<AegisAdvancedAutomationWorkflow> AdvancedWorkflows { get; } = [];
    public ObservableCollection<AdvancedWorkflowStepRow> AdvancedWorkflowSteps { get; } = [];
    public ObservableCollection<AegisResourceOrchestrationDecision> OrchestrationDecisions { get; } = [];
    public ObservableCollection<AegisSystemSnapshot> SystemSnapshots { get; } = [];
    public ObservableCollection<AegisSnapshotDiff> SnapshotDiffs { get; } = [];
    public ObservableCollection<AegisReliabilityLearningRecord> LearningRecords { get; } = [];
    public ObservableCollection<AegisPluginSdkContract> PluginSdkContracts { get; } = [];
    public ObservableCollection<AegisSecureBoundary> SecureBoundaries { get; } = [];
    public ObservableCollection<AegisCommandCenterSection> CommandCenterSections { get; } = [];
    public ObservableCollection<AegisDeviceComponent> DeviceComponents { get; } = [];
    public ObservableCollection<AegisContinuousAnalysisSignal> ContinuousSignals { get; } = [];
    public ObservableCollection<AegisDeviceInsight> DeviceInsights { get; } = [];
    public ObservableCollection<AegisStabilityEvent> StabilityEvents { get; } = [];
    public ObservableCollection<AegisReliabilityHeatmapCell> StabilityHeatmap { get; } = [];
    public ObservableCollection<AegisFailureCluster> FailureClusters { get; } = [];
    public ObservableCollection<AegisAdvancedDeviceProfile> AdvancedDeviceProfiles { get; } = [];
    public ObservableCollection<AegisEnvironmentSignal> EnvironmentSignals { get; } = [];
    public ObservableCollection<AegisVisualizationSystem> VisualizationSystems { get; } = [];
    public ObservableCollection<AegisRepairIntelligenceItem> RepairIntelligenceItems { get; } = [];
    public ObservableCollection<AegisLocalAssistantResponse> LocalAssistantResponses { get; } = [];
    public ObservableCollection<AegisTechnicianPanel> TechnicianPanels { get; } = [];
    public ObservableCollection<AegisProfessionalPluginCapability> ProfessionalPluginCapabilities { get; } = [];
    public ObservableCollection<AegisPlatformLayerDefinition> PlatformLayers { get; } = [];
    public ObservableCollection<AegisServiceContract> ServiceContracts { get; } = [];
    public ObservableCollection<AegisInternalMessage> InternalMessages { get; } = [];
    public ObservableCollection<AegisReliabilityGuard> ReliabilityGuards { get; } = [];
    public ObservableCollection<AegisStateValidationResult> StateValidationResults { get; } = [];
    public ObservableCollection<AegisDataStoreDescriptor> DataStores { get; } = [];
    public ObservableCollection<AegisPerformancePolicy> PerformancePolicies { get; } = [];
    public ObservableCollection<AegisSecurityControl> SecurityControls { get; } = [];
    public ObservableCollection<AegisTestScenario> TestScenarios { get; } = [];
    public ObservableCollection<AegisDocumentationTopic> DocumentationTopics { get; } = [];
    public ObservableCollection<AegisAccessibilityUxCheck> AccessibilityChecks { get; } = [];
    public ObservableCollection<AegisReleaseInfrastructureItem> ReleaseInfrastructureItems { get; } = [];
    public ObservableCollection<AegisWorkloadSignal> WorkloadSignals { get; } = [];
    public ObservableCollection<AegisAutonomousMaintenanceDecision> AutonomousMaintenanceDecisions { get; } = [];
    public ObservableCollection<AegisDynamicOptimizationPlan> DynamicOptimizationPlans { get; } = [];
    public ObservableCollection<AegisBehaviorSignal> BehaviorSignals { get; } = [];
    public ObservableCollection<AegisBehaviorInsight> BehaviorInsights { get; } = [];
    public ObservableCollection<AegisAdvancedRootCauseCase> AdvancedRootCauseCases { get; } = [];
    public ObservableCollection<AegisAutomationStudioWorkflow> AutomationStudioWorkflows { get; } = [];
    public ObservableCollection<AutomationStudioNodeRow> AutomationStudioNodes { get; } = [];
    public ObservableCollection<AegisDeviceAgingSignal> DeviceAgingSignals { get; } = [];
    public ObservableCollection<AegisSmartPriorityItem> SmartPriorities { get; } = [];
    public ObservableCollection<AegisTechnicianArtifact> TechnicianArtifacts { get; } = [];
    public ObservableCollection<AegisUnifiedEcosystemSignal> EcosystemSignals { get; } = [];
    public ObservableCollection<AegisOfflineCapabilityStatus> OfflineCapabilities { get; } = [];

    public ICommand RefreshCommand { get; }
    public ICommand LaunchSelectedCommand { get; }
    public ICommand GenerateReportCommand { get; }
    public ICommand GenerateDiagnosticBundleCommand { get; }

    public ModuleRow? SelectedModule
    {
        get => _selectedModule;
        set => SetProperty(ref _selectedModule, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string ScoreDetail
    {
        get => _scoreDetail;
        set => SetProperty(ref _scoreDetail, value);
    }

    public string SchedulerDetail
    {
        get => _schedulerDetail;
        set => SetProperty(ref _schedulerDetail, value);
    }

    public string CloudState
    {
        get => _cloudState;
        set => SetProperty(ref _cloudState, value);
    }

    public string CorrelationDetail
    {
        get => _correlationDetail;
        set => SetProperty(ref _correlationDetail, value);
    }

    public string EventDetail
    {
        get => _eventDetail;
        set => SetProperty(ref _eventDetail, value);
    }

    public string RecoveryDetail
    {
        get => _recoveryDetail;
        set => SetProperty(ref _recoveryDetail, value);
    }

    public string ReliabilityDetail
    {
        get => _reliabilityDetail;
        set => SetProperty(ref _reliabilityDetail, value);
    }

    public string MaintenanceDetail
    {
        get => _maintenanceDetail;
        set => SetProperty(ref _maintenanceDetail, value);
    }

    public string RuntimeDetail
    {
        get => _runtimeDetail;
        set => SetProperty(ref _runtimeDetail, value);
    }

    public string NotificationDetail
    {
        get => _notificationDetail;
        set => SetProperty(ref _notificationDetail, value);
    }

    public string SnapshotDetail
    {
        get => _snapshotDetail;
        set => SetProperty(ref _snapshotDetail, value);
    }

    public string DeviceModelDetail
    {
        get => _deviceModelDetail;
        set => SetProperty(ref _deviceModelDetail, value);
    }

    public string InsightDetail
    {
        get => _insightDetail;
        set => SetProperty(ref _insightDetail, value);
    }

    public string StabilityDetail
    {
        get => _stabilityDetail;
        set => SetProperty(ref _stabilityDetail, value);
    }

    public string ArchitectureDetail
    {
        get => _architectureDetail;
        set => SetProperty(ref _architectureDetail, value);
    }

    public string DataDetail
    {
        get => _dataDetail;
        set => SetProperty(ref _dataDetail, value);
    }

    public string ReleaseDetail
    {
        get => _releaseDetail;
        set => SetProperty(ref _releaseDetail, value);
    }

    public string AutonomyDetail
    {
        get => _autonomyDetail;
        set => SetProperty(ref _autonomyDetail, value);
    }

    public string WorkloadDetail
    {
        get => _workloadDetail;
        set => SetProperty(ref _workloadDetail, value);
    }

    public string BehaviorDetail
    {
        get => _behaviorDetail;
        set => SetProperty(ref _behaviorDetail, value);
    }

    public string PriorityDetail
    {
        get => _priorityDetail;
        set => SetProperty(ref _priorityDetail, value);
    }

    public string OfflineDetail
    {
        get => _offlineDetail;
        set => SetProperty(ref _offlineDetail, value);
    }

    private async Task RefreshAsync()
    {
        _paths.Ensure();
        var signals = BuildLauncherSignals();
        PlatformLayers.ReplaceWith(await _architecture.LoadLayersAsync());
        ServiceContracts.ReplaceWith(await _architecture.LoadContractsAsync());
        DataStores.ReplaceWith([await _dataStore.EnsureCreatedAsync()]);
        PerformancePolicies.ReplaceWith(await _performancePolicies.LoadPoliciesAsync());
        SecurityControls.ReplaceWith(await _platformSecurity.LoadControlsAsync());
        ReliabilityGuards.ReplaceWith(await _platformReliability.LoadGuardsAsync());
        DocumentationTopics.ReplaceWith(await _documentationIndex.LoadAsync());
        TestScenarios.ReplaceWith(await _testCatalog.LoadAsync());
        AccessibilityChecks.ReplaceWith(await _uxAudit.LoadChecksAsync());
        ReleaseInfrastructureItems.ReplaceWith(await _releaseInfrastructure.LoadAsync());
        await _apiGateway.EnqueueAsync(
            AegisInternalMessageKind.StateSnapshot,
            "Aegis.Launcher",
            "Aegis.Core",
            "contract.runtime.event-bus",
            new Dictionary<string, string> { ["phase"] = "12", ["intent"] = "autonomous-operations-refresh" },
            requiresAcknowledgement: false);
        InternalMessages.ReplaceWith(await _apiGateway.LoadAsync());
        EnvironmentSignals.ReplaceWith(await _environmentalAwareness.DetectAsync(signals));
        WorkloadSignals.ReplaceWith(await _workloadAwareness.DetectAsync(signals));
        var behaviorModel = await _behaviorEngine.AnalyzeAsync(signals, WorkloadSignals);
        BehaviorSignals.ReplaceWith(behaviorModel.Signals);
        BehaviorInsights.ReplaceWith(behaviorModel.Insights);
        OfflineCapabilities.ReplaceWith(await _offlineCapability.LoadAsync());
        await _telemetry.SeedSnapshotAsync("launcher", signals);

        var manifests = await _modules.LoadModulesAsync();
        var states = await _modules.LoadStatesAsync();
        Modules.ReplaceWith(manifests.Select(module =>
        {
            var state = states.FirstOrDefault(s => s.ModuleId == module.Id);
            return new ModuleRow(
                module.Id,
                module.Name,
                module.Kind,
                state?.Version ?? module.Version,
                state?.State ?? AegisModuleState.NotInstalled,
                state?.HealthScore ?? 0,
                string.Join(", ", module.Capabilities),
                module.ExecutablePath);
        }));

        var telemetry = await _telemetry.LoadAsync();
        _lastReport = _intelligence.Correlate(telemetry, states);
        HealthSignals.ReplaceWith(_lastReport.Signals);

        var rootCauseChains = _correlation.Analyze(telemetry, states);
        RootCauseChains.ReplaceWith(rootCauseChains);

        var graph = _knowledgeGraph.Build(telemetry, rootCauseChains);
        KnowledgeNodes.ReplaceWith(graph.Nodes);
        KnowledgeEdges.ReplaceWith(graph.Edges);

        var profiles = _profiles.LoadProfiles();
        var activeProfile = profiles.First(profile => profile.Kind == AegisHealthProfileKind.GamingStability);
        HealthProfiles.ReplaceWith(profiles.Select(profile => new ProfileRow(profile.Name, profile.Description, string.Join(", ", profile.FocusAreas), string.Join(", ", profile.SafeActions))));

        var workflows = _workflowEngine.BuildWorkflows(rootCauseChains, activeProfile.Kind);
        DiagnosticWorkflows.ReplaceWith(workflows);
        WorkflowSteps.ReplaceWith(workflows.SelectMany(workflow => workflow.Steps.Select(step => new WorkflowStepRow(workflow.Problem, $"{step.Order}. {step.Name}", step.EvidenceSource, step.SuggestedAction, step.RequiresConfirmation))));

        var assistedRecommendations = await _recommendations.GenerateAsync(rootCauseChains, workflows, activeProfile);
        AssistedRecommendations.ReplaceWith(assistedRecommendations);
        OptimizationProjections.ReplaceWith(_simulation.Simulate(assistedRecommendations, signals));

        var baselines = await _baselines.LoadOrCreateAsync(signals);
        var anomalies = _baselines.DetectAnomalies(signals, baselines);
        PerformanceBaselines.ReplaceWith(baselines);
        BaselineAnomalies.ReplaceWith(anomalies);
        DeviceAgingSignals.ReplaceWith(await _deviceHealthModel.AnalyzeAsync(signals, baselines));
        DynamicOptimizationPlans.ReplaceWith(await _dynamicOptimization.BuildAsync(signals, WorkloadSignals, BehaviorInsights, DeviceAgingSignals));
        AutonomousMaintenanceDecisions.ReplaceWith(await _autonomousMaintenance.PlanAsync(signals, WorkloadSignals, BehaviorInsights));
        var continuousSignals = await _continuousAnalysis.AnalyzeAsync(telemetry, signals, anomalies, EnvironmentSignals);
        ContinuousSignals.ReplaceWith(continuousSignals);

        _lastEvents = await _events.ObserveAsync(signals, rootCauseChains);
        RealtimeEvents.ReplaceWith(_lastEvents);

        _lastSystemState = await _systemState.BuildAsync(telemetry, rootCauseChains, _lastEvents, anomalies);
        ReliabilityScores.ReplaceWith(_lastSystemState.Scores);
        SystemStateAreas.ReplaceWith(_lastSystemState.Areas);

        _lastReliabilityPatterns = _reliabilityEngineering.Analyze(_lastSystemState, rootCauseChains, _lastEvents, anomalies);
        ReliabilityPatterns.ReplaceWith(_lastReliabilityPatterns);
        var stabilityAnalytics = await _stabilityAnalytics.BuildAsync(_lastEvents, signals, _lastReliabilityPatterns);
        StabilityEvents.ReplaceWith(stabilityAnalytics.Events);
        StabilityHeatmap.ReplaceWith(stabilityAnalytics.Heatmap);
        FailureClusters.ReplaceWith(stabilityAnalytics.Clusters);
        AdvancedRootCauseCases.ReplaceWith(await _advancedRootCause.AnalyzeAsync(_lastEvents, _lastReliabilityPatterns, BehaviorInsights, DeviceAgingSignals, signals));

        var repairFlows = _repairIntelligence.BuildFlows(_lastReliabilityPatterns, _lastSystemState);
        RepairFlows.ReplaceWith(repairFlows);
        RepairStages.ReplaceWith(repairFlows.SelectMany(flow => flow.Stages.Select(stage => new RepairStageRow(flow.Name, $"{stage.Order}. {stage.Stage}", stage.Purpose, stage.Simulation, stage.SafeExecution, stage.Verification, stage.Rollback, stage.Status))));

        AutomationRules.ReplaceWith(await _automationRules.EvaluateAsync(signals));

        _lastStorageFindings = _storageIntelligence.Analyze(signals);
        StorageFindings.ReplaceWith(_lastStorageFindings);

        _lastRuntimeItems = _runtimeMapper.Map(signals);
        RuntimeItems.ReplaceWith(_lastRuntimeItems);

        await _recovery.EnsureDefaultRecoveryModelAsync();
        RecoveryCheckpoints.ReplaceWith(await _recovery.LoadCheckpointsAsync());
        RollbackChains.ReplaceWith(await _recovery.LoadRollbackChainsAsync());
        StateValidationResults.ReplaceWith(await _platformReliability.ValidateStateAsync(DataStores, InternalMessages, RollbackChains));

        DeviceProfiles.ReplaceWith((await _deviceAwareness.LoadOrCreateAsync(_lastSystemState)).Select(device => new DeviceProfileRow(device.DeviceName, device.Role, device.LocalOnly, device.OverallHealth, device.LastSeen, string.Join(", ", device.SharedPresets), string.Join(", ", device.ComparisonNotes))));
        DiagnosticBundles.ReplaceWith(await _diagnosticBundles.LoadHistoryAsync());
        MaintenanceItems.ReplaceWith(_maintenanceCenter.Build(_lastSystemState, _lastReliabilityPatterns, repairFlows, assistedRecommendations, AutomationRules, _lastStorageFindings, DiagnosticBundles, RecoveryCheckpoints));
        Tasks.ReplaceWith(await _scheduler.LoadTasksAsync());
        TaskExecutions.ReplaceWith(await _scheduler.LoadExecutionsAsync());
        HardwareFindings.ReplaceWith(_hardware.Analyze(signals));

        var boundaries = _secureBoundaries.LoadBoundaries();
        SecureBoundaries.ReplaceWith(boundaries);

        var runtimeStatus = await _runtimeCore.BuildStatusAsync(states, _lastSystemState, boundaries);
        RuntimeComponents.ReplaceWith(runtimeStatus.Components);

        var busEvents = await _eventBus.PublishFromStateAsync(_lastSystemState, _lastEvents, _lastReliabilityPatterns);
        EventBusEvents.ReplaceWith(busEvents);
        EventSubscriptions.ReplaceWith(await _eventBus.LoadSubscriptionsAsync());

        var crossModuleInsights = _crossModule.Analyze(rootCauseChains, _lastReliabilityPatterns, _lastEvents, assistedRecommendations, anomalies);
        CrossModuleInsights.ReplaceWith(crossModuleInsights);
        SmartPriorities.ReplaceWith(await _smartPrioritization.RankAsync(AdvancedRootCauseCases, DynamicOptimizationPlans, DeviceAgingSignals, AutonomousMaintenanceDecisions));
        EcosystemSignals.ReplaceWith(await _multiToolIntelligence.CorrelateAsync(states, crossModuleInsights, AdvancedRootCauseCases, SmartPriorities));
        TechnicianArtifacts.ReplaceWith(await _advancedTechnicianTooling.BuildCatalogAsync(AdvancedRootCauseCases, DeviceAgingSignals, SmartPriorities));

        var workflowTemplates = await _advancedWorkflows.LoadOrCreateAsync();
        var evaluatedWorkflows = _advancedWorkflows.Evaluate(workflowTemplates, _lastSystemState, crossModuleInsights);
        AdvancedWorkflows.ReplaceWith(evaluatedWorkflows);
        AdvancedWorkflowSteps.ReplaceWith(evaluatedWorkflows.SelectMany(workflow => workflow.Steps.Select(step => new AdvancedWorkflowStepRow(
            workflow.Name,
            $"{step.Order}. {step.Name}",
            step.TargetModule,
            step.Preview,
            step.RequiresConfirmation,
            step.RequiresRollbackCheckpoint))));
        var studioTemplates = await _automationStudio.LoadOrCreateAsync();
        var studioWorkflows = _automationStudio.Evaluate(studioTemplates, signals, WorkloadSignals);
        AutomationStudioWorkflows.ReplaceWith(studioWorkflows);
        AutomationStudioNodes.ReplaceWith(studioWorkflows.SelectMany(workflow => workflow.Nodes.Select(node => new AutomationStudioNodeRow(
            workflow.Name,
            node.Label,
            node.Kind,
            node.Detail,
            node.RequiresConfirmation,
            node.RequiresRollbackCheckpoint))));

        Notifications.ReplaceWith(await _notificationCenter.BuildFromEventsAsync(busEvents, assistedRecommendations));
        var runtimeOrchestration = _orchestration.Plan(signals, _lastSystemState, busEvents);
        var maintenanceOrchestration = await _maintenancePolicy.PlanAsync(PerformancePolicies, signals, EnvironmentSignals);
        OrchestrationDecisions.ReplaceWith(runtimeOrchestration.Concat(maintenanceOrchestration).OrderByDescending(item => item.ConfidenceScore));

        await _snapshots.CaptureAsync(signals, states);
        SystemSnapshots.ReplaceWith(await _snapshots.LoadSnapshotsAsync());
        SnapshotDiffs.ReplaceWith(await _snapshots.LoadDiffsAsync());

        var unifiedDeviceModel = await _deviceModel.BuildAsync(signals, states, _lastRuntimeItems, _lastStorageFindings, HardwareFindings, Tasks, SystemSnapshots, boundaries);
        DeviceComponents.ReplaceWith(unifiedDeviceModel.Components);

        var deviceInsights = await _insightEngine.GenerateAsync(unifiedDeviceModel, continuousSignals, stabilityAnalytics, telemetry, _lastStorageFindings, EnvironmentSignals);
        DeviceInsights.ReplaceWith(deviceInsights);
        AdvancedDeviceProfiles.ReplaceWith(await _advancedDeviceProfiles.BuildAsync(EnvironmentSignals, deviceInsights));
        VisualizationSystems.ReplaceWith(await _visualSystems.BuildAsync(unifiedDeviceModel, deviceInsights, stabilityAnalytics, telemetry));

        LearningRecords.ReplaceWith(await _learning.LearnAsync(assistedRecommendations, SnapshotDiffs, _lastReliabilityPatterns));
        PluginSdkContracts.ReplaceWith(await _pluginSdk.LoadContractsAsync());
        var recoveryRepairItems = await _recoveryRepairIntelligence.AnalyzeAsync(repairFlows, RollbackChains, LearningRecords, _lastReliabilityPatterns);
        var repairPolicyItems = await _repairPolicy.ValidateAsync(repairFlows, RollbackChains, StateValidationResults);
        RepairIntelligenceItems.ReplaceWith(recoveryRepairItems.Concat(repairPolicyItems).OrderByDescending(item => item.ConfidenceScore));
        LocalAssistantResponses.ReplaceWith(await _localAssistant.GenerateAsync(deviceInsights, assistedRecommendations, stabilityAnalytics, RepairIntelligenceItems));
        TechnicianPanels.ReplaceWith(await _technicianMode.LoadPanelsAsync());
        ProfessionalPluginCapabilities.ReplaceWith(await _professionalPluginEcosystem.BuildAsync(PluginSdkContracts));

        var commandSections = _commandCenter.Build(runtimeStatus, _lastSystemState, Notifications, MaintenanceItems, CrossModuleInsights, OrchestrationDecisions, AdvancedWorkflows).ToList();
        commandSections.Add(new AegisCommandCenterSection("command.device-model", "Device Model", $"{DeviceComponents.Count} holistic components modeled.", unifiedDeviceModel.HolisticHealthScore.ToString(), unifiedDeviceModel.HolisticHealthScore >= 80 ? "Healthy" : "Review", unifiedDeviceModel.ActiveConstraints.FirstOrDefault() ?? "No active constraints.", 100 - unifiedDeviceModel.HolisticHealthScore));
        commandSections.Add(new AegisCommandCenterSection("command.passive-intelligence", "Passive Intelligence", $"{DeviceInsights.Count} insights from {ContinuousSignals.Count} passive signals.", DeviceInsights.Count.ToString(), DeviceInsights.Any(item => item.ImpactScore >= 80) ? "Actionable" : "Quiet", DeviceInsights.FirstOrDefault()?.SuggestedAction ?? "Continue passive analysis.", DeviceInsights.FirstOrDefault()?.ImpactScore ?? 35));
        commandSections.Add(new AegisCommandCenterSection("command.stability-analytics", "Stability Analytics", $"{StabilityEvents.Count} events and {FailureClusters.Count} clusters.", FailureClusters.Count.ToString(), FailureClusters.Any() ? "Clustered" : "Stable", FailureClusters.FirstOrDefault()?.LikelyCause ?? "No failure cluster is active.", FailureClusters.FirstOrDefault()?.ConfidenceScore ?? 30));
        commandSections.Add(new AegisCommandCenterSection("command.architecture", "Platform Architecture", $"{PlatformLayers.Count} layers and {ServiceContracts.Count} contracts.", ServiceContracts.Count.ToString(), StateValidationResults.Any(item => !item.IsValid) ? "Validate" : "Hardened", StateValidationResults.FirstOrDefault(item => !item.IsValid)?.RepairSuggestion ?? "Layer contracts are available for subsystem communication.", StateValidationResults.Any(item => !item.IsValid) ? 82 : 42));
        commandSections.Add(new AegisCommandCenterSection("command.data-layer", "Data Layer", $"{DataStores.Count} SQLite store descriptor with {DataStores.FirstOrDefault()?.Tables.Count ?? 0} tables.", DataStores.FirstOrDefault()?.SchemaVersion.ToString() ?? "0", DataStores.Any(item => !item.IntegrityStatus.Contains("Healthy", StringComparison.OrdinalIgnoreCase)) ? "Repair" : "Healthy", DataStores.FirstOrDefault()?.IntegrityStatus ?? "Data store not initialized.", 48));
        commandSections.Add(new AegisCommandCenterSection("command.release", "Release Infrastructure", $"{ReleaseInfrastructureItems.Count} release controls and {TestScenarios.Count} test scenarios.", ReleaseInfrastructureItems.Count.ToString(), TestScenarios.Any(item => !item.Automated) ? "Mixed" : "Automated", "Run tests, safety scan, publish, artifact version checks, and retain rollback metadata.", 44));
        commandSections.Add(new AegisCommandCenterSection("command.autonomy", "Autonomous Operations", $"{AutonomousMaintenanceDecisions.Count} maintenance decisions with {WorkloadSignals.Count} workload guards.", AutonomousMaintenanceDecisions.Count.ToString(), AutonomousMaintenanceDecisions.Any(item => item.RequiresConfirmation) ? "Approval Needed" : "Passive", AutonomousMaintenanceDecisions.OrderByDescending(item => item.ConfidenceScore).FirstOrDefault()?.WorkloadGuard ?? "Continue passive scheduling.", AutonomousMaintenanceDecisions.OrderByDescending(item => item.ConfidenceScore).FirstOrDefault()?.ConfidenceScore ?? 50));
        commandSections.Add(new AegisCommandCenterSection("command.behavior", "Behavior Model", $"{BehaviorInsights.Count} insights from {BehaviorSignals.Count} behavior signals.", BehaviorInsights.Count.ToString(), BehaviorInsights.Any(item => item.ConfidenceScore >= 85) ? "Personalized" : "Learning", BehaviorInsights.OrderByDescending(item => item.ConfidenceScore).FirstOrDefault()?.PersonalizedPlan ?? "Keep learning local usage patterns.", BehaviorInsights.OrderByDescending(item => item.ConfidenceScore).FirstOrDefault()?.ConfidenceScore ?? 45));
        commandSections.Add(new AegisCommandCenterSection("command.priorities", "Smart Priorities", $"{SmartPriorities.Count} ranked items across maintenance, root cause, aging, and optimization.", SmartPriorities.Count.ToString(), SmartPriorities.Any(item => item.PriorityScore >= 85) ? "High Impact" : "Balanced", SmartPriorities.OrderByDescending(item => item.PriorityScore).FirstOrDefault()?.SuggestedAction ?? "No urgent action ranked.", SmartPriorities.OrderByDescending(item => item.PriorityScore).FirstOrDefault()?.PriorityScore ?? 40));
        commandSections.Add(new AegisCommandCenterSection("command.offline", "Offline Capability", $"{OfflineCapabilities.Count(item => item.AvailableOffline)} local-first capabilities validated.", OfflineCapabilities.Count.ToString(), OfflineCapabilities.All(item => item.AvailableOffline) ? "Offline Ready" : "Review", OfflineCapabilities.FirstOrDefault(item => !item.AvailableOffline)?.Validation ?? "Core intelligence remains local and cloud-optional.", 41));
        CommandCenterSections.ReplaceWith(commandSections.OrderByDescending(section => section.PriorityScore));

        Visualizations.ReplaceWith(_visualization.Build(graph, rootCauseChains, telemetry, anomalies).Select(artifact => new VisualizationRow(
            artifact.Title,
            artifact.Kind,
            artifact.Summary,
            string.Join(", ", artifact.Nodes.Take(5)),
            string.Join(", ", artifact.Edges.Take(5)),
            string.Join(", ", artifact.Series.Select(item => $"{item.Key}: {item.Value:0.#}")))));

        RescueTools.ReplaceWith(await _rescue.LoadToolsAsync());
        Marketplace.ReplaceWith((await _marketplace.LoadCatalogAsync()).Select(entry => new MarketplaceRow(entry.Manifest.Name, entry.Manifest.Kind, entry.Trusted, entry.Installed, entry.Description)));

        var cloud = await _cloud.LoadAsync();
        CloudState = cloud.EnableAccount ? "Cloud Optional: Enabled" : "Cloud Optional: Offline";
        ScoreDetail = $"Unified health score {_lastReport.OverallScore}";
        SchedulerDetail = $"{Tasks.Count} task definitions, {TaskExecutions.Count} executions";
        CorrelationDetail = $"{RootCauseChains.Count} root-cause chains, {KnowledgeNodes.Count} graph nodes";
        EventDetail = $"{RealtimeEvents.Count} events, {BaselineAnomalies.Count} baseline anomalies";
        RecoveryDetail = $"{RecoveryCheckpoints.Count} checkpoints, {RollbackChains.Count} rollback chains";
        ReliabilityDetail = $"Overall device health {_lastSystemState.OverallDeviceHealth}, {ReliabilityPatterns.Count} prevention patterns";
        MaintenanceDetail = $"{MaintenanceItems.Count} center items, {RepairFlows.Count} repair flows";
        RuntimeDetail = $"{runtimeStatus.OverallState}, {RuntimeComponents.Count} capabilities";
        NotificationDetail = $"{Notifications.Count} alerts, {EventBusEvents.Count} bus events";
        SnapshotDetail = $"{SystemSnapshots.Count} snapshots, {SnapshotDiffs.Count} drift reports";
        DeviceModelDetail = $"{DeviceComponents.Count} components, score {unifiedDeviceModel.HolisticHealthScore}";
        InsightDetail = $"{DeviceInsights.Count} insights, {ContinuousSignals.Count} passive signals";
        StabilityDetail = $"{StabilityEvents.Count} events, {FailureClusters.Count} clusters";
        ArchitectureDetail = $"{PlatformLayers.Count} layers, {ServiceContracts.Count} contracts";
        DataDetail = $"{DataStores.FirstOrDefault()?.SchemaVersion ?? 0} schema, {StateValidationResults.Count(item => !item.IsValid)} validation issues";
        ReleaseDetail = $"{ReleaseInfrastructureItems.Count} release controls, {TestScenarios.Count} tests";
        AutonomyDetail = $"{AutonomousMaintenanceDecisions.Count} decisions, {AutomationStudioWorkflows.Count} studio workflows";
        WorkloadDetail = $"{WorkloadSignals.Count} workloads, top pressure {WorkloadSignals.OrderByDescending(item => item.ResourcePressureScore).FirstOrDefault()?.ResourcePressureScore ?? 0}";
        BehaviorDetail = $"{BehaviorInsights.Count} insights, {DeviceAgingSignals.Count} aging signals";
        PriorityDetail = $"{SmartPriorities.Count} ranked items, {AdvancedRootCauseCases.Count} advanced RCA cases";
        OfflineDetail = $"{OfflineCapabilities.Count(item => item.AvailableOffline)} offline capabilities, {EcosystemSignals.Count} ecosystem signals";
        Status = $"Aegis Desktop Platform refreshed at {DateTimeOffset.Now:T}.";
    }

    private void LaunchSelected()
    {
        if (SelectedModule is null)
        {
            Status = "Select a module first.";
            return;
        }

        if (SelectedModule.State == AegisModuleState.NotInstalled || string.IsNullOrWhiteSpace(SelectedModule.ExecutablePath))
        {
            Status = $"{SelectedModule.Name} is registered but not installed yet.";
            return;
        }

        var candidate = Path.Combine(AppContext.BaseDirectory, SelectedModule.ExecutablePath);
        if (!File.Exists(candidate))
        {
            Status = $"{SelectedModule.Name} executable was not found in the launcher folder.";
            return;
        }

        Process.Start(new ProcessStartInfo(candidate) { UseShellExecute = true });
        Status = $"Launched {SelectedModule.Name}.";
    }

    private async Task GenerateReportAsync()
    {
        var request = new AegisReportRequest(
            AegisReportKind.Pdf,
            "Aegis Desktop Platform Report",
            _paths.Reports,
            new Dictionary<string, string>
            {
                ["mode"] = "launcher",
                ["cloud"] = CloudState,
                ["modules"] = Modules.Count.ToString()
            });

        var artifact = await _reports.GenerateAsync(request, _lastReport);
        Status = $"Report generated: {artifact.Path}";
    }

    private async Task GenerateDiagnosticBundleAsync()
    {
        var bundle = await _diagnosticBundles.CreatePreviewBundleAsync(
            AegisDiagnosticBundleKind.Reliability,
            _lastSystemState,
            _lastReliabilityPatterns,
            _lastEvents,
            _lastStorageFindings,
            _lastRuntimeItems);

        DiagnosticBundles.ReplaceWith(await _diagnosticBundles.LoadHistoryAsync());
        Status = $"Diagnostic bundle generated locally: {bundle.OutputPath}";
    }

    private static IReadOnlyDictionary<string, double> BuildLauncherSignals()
    {
        var processes = SafeProcesses();
        var browserProcesses = processes.Where(IsBrowserProcess).ToList();
        var overlayProcesses = processes.Count(IsOverlayProcess);
        var streamingProcesses = processes.Count(IsStreamingProcess);
        var developmentProcesses = processes.Count(IsDevelopmentProcess);
        var virtualMachineProcesses = processes.Count(IsVirtualMachineProcess);
        var videoEditorProcesses = processes.Count(IsVideoEditorProcess);
        var browserRamBytes = browserProcesses.Sum(SafeWorkingSet);
        var driveStats = SystemDriveStats();
        var systemDriveUsage = driveStats.UsedPercent;
        var ramUsageEstimate = Math.Clamp(processes.Sum(SafeWorkingSet) / (16d * 1024d * 1024d * 1024d) * 100d, 0, 100);
        var startupSlowdownEstimate = Math.Clamp((processes.Count - 70) * 0.08 + Math.Max(0, systemDriveUsage - 75) * 0.1, 0, 30);
        var bootSeconds = Math.Clamp(28 + startupSlowdownEstimate, 18, 120);

        return new Dictionary<string, double>
        {
            ["CpuUsagePercent"] = 0,
            ["RamUsagePercent"] = ramUsageEstimate,
            ["DiskUsagePercent"] = systemDriveUsage,
            ["DiskFreePercent"] = driveStats.FreePercent,
            ["StartupAppCount"] = 8,
            ["StartupSlowdownSeconds"] = startupSlowdownEstimate,
            ["BootTimeSeconds"] = bootSeconds,
            ["BrowserProcessCount"] = browserProcesses.Count,
            ["BrowserRamBytes"] = browserRamBytes,
            ["StreamingProcessCount"] = streamingProcesses,
            ["DeveloperToolProcessCount"] = developmentProcesses,
            ["VirtualMachineProcessCount"] = virtualMachineProcesses,
            ["VideoEditorProcessCount"] = videoEditorProcesses,
            ["RenderingProcessCount"] = videoEditorProcesses,
            ["NetworkUploadMbps"] = 0,
            ["BackgroundProcessCount"] = processes.Count,
            ["GameCrashCount"] = 0,
            ["GamingStutterEvents"] = 0,
            ["FailedUpdateCount"] = 0,
            ["ServiceCorruptionSignals"] = 0,
            ["BsodCount"] = 0,
            ["DefenderDisabled"] = 0,
            ["FirewallDisabled"] = 0,
            ["SecurityCenterWarnings"] = 0,
            ["AppCrashCount"] = 0,
            ["AppHangCount"] = 0,
            ["UnexpectedShutdownCount"] = 0,
            ["MemoryLeakSignals"] = 0,
            ["DriverWarningCount"] = 0,
            ["DiskHealthWarnings"] = 0,
            ["SsdWearPercent"] = 0,
            ["CacheGrowthBytes"] = 0,
            ["GameStorageBytes"] = 0,
            ["DuplicateCandidateBytes"] = 0,
            ["OverlayConflictCount"] = overlayProcesses,
            ["CriticalServiceCrashes"] = 0,
            ["NetworkErrorCount"] = 0,
            ["NetworkDropCount"] = 0,
            ["DnsFailureCount"] = 0,
            ["DirectXLevel"] = 0,
            ["VulkanSupport"] = 0,
            ["OpenGlSupport"] = 0,
            ["VisualCppRuntimeCount"] = 0,
            ["GpuApiWarningCount"] = 0,
            ["CpuTemperatureCelsius"] = 0,
            ["GpuTemperatureCelsius"] = 0,
            ["BatteryWearPercent"] = 0,
            ["FanRpmMissing"] = 0,
            ["MemoryErrorSignals"] = 0,
            ["PowerThrottleSignals"] = 0,
            ["OnBattery"] = 0,
            ["NetworkLimited"] = 0,
            ["ExternalDisplayCount"] = 0,
            ["DockedLaptopMode"] = 0
        };
    }

    private static List<Process> SafeProcesses()
    {
        try
        {
            return Process.GetProcesses().ToList();
        }
        catch
        {
            return [];
        }
    }

    private static bool IsBrowserProcess(Process process)
    {
        var name = SafeProcessName(process);
        return name.Contains("chrome", StringComparison.OrdinalIgnoreCase)
            || name.Contains("msedge", StringComparison.OrdinalIgnoreCase)
            || name.Contains("firefox", StringComparison.OrdinalIgnoreCase)
            || name.Contains("brave", StringComparison.OrdinalIgnoreCase)
            || name.Contains("opera", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsOverlayProcess(Process process)
    {
        var name = SafeProcessName(process);
        return name.Contains("discord", StringComparison.OrdinalIgnoreCase)
            || name.Contains("steam", StringComparison.OrdinalIgnoreCase)
            || name.Contains("nvidia", StringComparison.OrdinalIgnoreCase)
            || name.Contains("amd", StringComparison.OrdinalIgnoreCase)
            || name.Contains("overwolf", StringComparison.OrdinalIgnoreCase)
            || name.Contains("obs", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsStreamingProcess(Process process)
    {
        var name = SafeProcessName(process);
        return name.Contains("obs", StringComparison.OrdinalIgnoreCase)
            || name.Contains("streamlabs", StringComparison.OrdinalIgnoreCase)
            || name.Contains("xsplit", StringComparison.OrdinalIgnoreCase)
            || name.Contains("twitch", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDevelopmentProcess(Process process)
    {
        var name = SafeProcessName(process);
        return name.Contains("devenv", StringComparison.OrdinalIgnoreCase)
            || name.Contains("code", StringComparison.OrdinalIgnoreCase)
            || name.Contains("rider", StringComparison.OrdinalIgnoreCase)
            || name.Contains("dotnet", StringComparison.OrdinalIgnoreCase)
            || name.Contains("msbuild", StringComparison.OrdinalIgnoreCase)
            || name.Contains("node", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsVirtualMachineProcess(Process process)
    {
        var name = SafeProcessName(process);
        return name.Contains("vmware", StringComparison.OrdinalIgnoreCase)
            || name.Contains("virtualbox", StringComparison.OrdinalIgnoreCase)
            || name.Contains("vbox", StringComparison.OrdinalIgnoreCase)
            || name.Contains("qemu", StringComparison.OrdinalIgnoreCase)
            || name.Contains("wsl", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsVideoEditorProcess(Process process)
    {
        var name = SafeProcessName(process);
        return name.Contains("premiere", StringComparison.OrdinalIgnoreCase)
            || name.Contains("afterfx", StringComparison.OrdinalIgnoreCase)
            || name.Contains("resolve", StringComparison.OrdinalIgnoreCase)
            || name.Contains("davinci", StringComparison.OrdinalIgnoreCase)
            || name.Contains("handbrake", StringComparison.OrdinalIgnoreCase)
            || name.Contains("ffmpeg", StringComparison.OrdinalIgnoreCase);
    }

    private static string SafeProcessName(Process process)
    {
        try
        {
            return process.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static long SafeWorkingSet(Process process)
    {
        try
        {
            return process.WorkingSet64;
        }
        catch
        {
            return 0;
        }
    }

    private static (double UsedPercent, double FreePercent) SystemDriveStats()
    {
        try
        {
            var root = Path.GetPathRoot(Environment.SystemDirectory);
            var drive = DriveInfo.GetDrives().FirstOrDefault(item => item.IsReady && item.Name.Equals(root, StringComparison.OrdinalIgnoreCase))
                ?? DriveInfo.GetDrives().FirstOrDefault(item => item.IsReady);

            if (drive is null || drive.TotalSize <= 0)
            {
                return (0, 0);
            }

            var freePercent = drive.AvailableFreeSpace / (double)drive.TotalSize * 100;
            return (Math.Round(100 - freePercent, 2), Math.Round(freePercent, 2));
        }
        catch
        {
            return (0, 0);
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}

public sealed record ModuleRow(string Id, string Name, AegisModuleKind Kind, string Version, AegisModuleState State, int HealthScore, string Capabilities, string ExecutablePath);

public sealed record MarketplaceRow(string Name, AegisPluginKind Kind, bool Trusted, bool Installed, string Description);

public sealed record WorkflowStepRow(string Workflow, string Step, string EvidenceSource, string SuggestedAction, bool RequiresConfirmation);

public sealed record ProfileRow(string Name, string Description, string FocusAreas, string SafeActions);

public sealed record VisualizationRow(string Title, string Kind, string Summary, string Nodes, string Edges, string Series);

public sealed record RepairStageRow(string Flow, string Stage, string Purpose, string Simulation, string SafeExecution, string Verification, string Rollback, string Status);

public sealed record DeviceProfileRow(string DeviceName, string Role, bool LocalOnly, int OverallHealth, string LastSeen, string SharedPresets, string ComparisonNotes);

public sealed record AdvancedWorkflowStepRow(string Workflow, string Step, string TargetModule, string Preview, bool RequiresConfirmation, bool RequiresRollbackCheckpoint);

public sealed record AutomationStudioNodeRow(string Workflow, string Label, AegisAutomationStudioNodeKind Kind, string Detail, bool RequiresConfirmation, bool RequiresRollbackCheckpoint);

public sealed class LauncherCommand : ICommand
{
    private readonly Func<Task>? _asyncExecute;
    private readonly Action? _execute;

    public LauncherCommand(Func<Task> execute)
    {
        _asyncExecute = execute;
    }

    public LauncherCommand(Action execute)
    {
        _execute = execute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => true;

    public async void Execute(object? parameter)
    {
        if (_asyncExecute is not null)
        {
            await _asyncExecute();
            return;
        }

        _execute?.Invoke();
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

public static class LauncherCollectionExtensions
{
    public static void ReplaceWith<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
    {
        collection.Clear();
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
