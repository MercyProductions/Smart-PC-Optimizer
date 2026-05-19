using System.Collections.ObjectModel;
using System.Windows;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly ScannerService _scannerService;
    private readonly CleanupService _cleanupService;
    private readonly AppDataStore _store;
    private readonly HealthTimelineService _timelineService;
    private readonly SmartAlertService _alertService;
    private NavigationItem? _currentNavigation;
    private ViewModelBase? _currentViewModel;
    private bool _isBusy;
    private string _status = "Ready";

    public MainViewModel(
        ScannerService scannerService,
        CleanupService cleanupService,
        StartupService startupService,
        ProcessService processService,
        ServicesAnalyzer servicesAnalyzer,
        ServiceControlService serviceControlService,
        PowerPlanService powerPlanService,
        WindowsRepairService repairService,
        PrivacyService privacyService,
        DiagnosticsService diagnosticsService,
        ScanReportExportService reportExportService,
        SmartMaintenanceService smartMaintenanceService,
        HealthTimelineService timelineService,
        SmartAlertService alertService,
        TroubleshooterIntegrationService troubleshooterIntegrationService,
        AppProfileService appProfileService,
        DeepReportService deepReportService,
        RealTimeMonitoringService realTimeMonitoringService,
        PredictiveHealthService predictiveHealthService,
        AdvancedStartupAnalyzerService advancedStartupAnalyzerService,
        AdvancedServiceIntelligenceService advancedServiceIntelligenceService,
        SystemInventoryService systemInventoryService,
        DriverIntelligenceService driverIntelligenceService,
        AdvancedGamingOptimizationService advancedGamingOptimizationService,
        PluginRegistryService pluginRegistryService,
        LocalAiRecommendationService localAiRecommendationService,
        AppDataStore store,
        RollbackService rollbackService,
        RollbackSelfTestService rollbackSelfTestService)
    {
        _scannerService = scannerService;
        _cleanupService = cleanupService;
        _store = store;
        _timelineService = timelineService;
        _alertService = alertService;

        Dashboard = new DashboardViewModel(RunScanAsync, OptimizeSafelyAsync);
        SmartMaintenance = new SmartMaintenanceViewModel(smartMaintenanceService);
        HealthTimeline = new HealthTimelineViewModel(timelineService);
        SystemReadiness = new SystemReadinessViewModel(scannerService, troubleshooterIntegrationService);
        AppProfiles = new AppProfilesViewModel(appProfileService);
        SmartAlerts = new SmartAlertsViewModel(alertService);
        DeepReports = new DeepReportsViewModel(deepReportService);
        OperationsEcosystem = new OperationsEcosystemViewModel();
        RealTimeMonitor = new RealTimeMonitorViewModel(realTimeMonitoringService);
        PredictiveHealth = new PredictiveHealthViewModel(predictiveHealthService);
        AdvancedStartup = new AdvancedStartupViewModel(advancedStartupAnalyzerService);
        ServiceIntelligence = new ServiceIntelligenceViewModel(advancedServiceIntelligenceService);
        SystemInventory = new SystemInventoryViewModel(systemInventoryService);
        DriverIntelligence = new DriverIntelligenceViewModel(driverIntelligenceService);
        GamingOptimization = new GamingOptimizationViewModel(advancedGamingOptimizationService, store);
        PluginCenter = new PluginCenterViewModel(pluginRegistryService);
        LocalAiRecommendations = new LocalAiRecommendationsViewModel(localAiRecommendationService, scannerService);
        ScanResults = new ScanResultsViewModel(RunScanAsync, scannerService, reportExportService);
        Cleanup = new CleanupViewModel(cleanupService, store);
        Startup = new StartupViewModel(startupService, store);
        Processes = new ProcessesViewModel(processService, store);
        Services = new ServicesViewModel(servicesAnalyzer, serviceControlService, store);
        GamingMode = new GamingModeViewModel(powerPlanService, processService, store);
        Storage = new StorageViewModel();
        RepairTools = new RepairToolsViewModel(repairService);
        Privacy = new PrivacyViewModel(privacyService, store);
        History = new HistoryViewModel(store, rollbackService);
        RestoreHistory = new RestoreHistoryViewModel(store, rollbackService, rollbackSelfTestService);
        Diagnostics = new DiagnosticsViewModel(diagnosticsService, repairService);
        Settings = new SettingsViewModel(store);

        NavigationItems =
        [
            new NavigationItem { Title = "Dashboard", Glyph = "\uE9D2", ViewModel = Dashboard },
            new NavigationItem { Title = "Smart Scan", Glyph = "\uE9A6", ViewModel = ScanResults },
            new NavigationItem { Title = "Cleanup", Glyph = "\uE74D", ViewModel = Cleanup },
            new NavigationItem { Title = "Startup Manager", Glyph = "\uE8B7", ViewModel = Startup },
            new NavigationItem { Title = "Processes", Glyph = "\uE950", ViewModel = Processes },
            new NavigationItem { Title = "Services", Glyph = "\uE713", ViewModel = Services },
            new NavigationItem { Title = "Gaming Mode", Glyph = "\uE7FC", ViewModel = GamingMode },
            new NavigationItem { Title = "Storage", Glyph = "\uEDA2", ViewModel = Storage },
            new NavigationItem { Title = "Repair Tools", Glyph = "\uE90F", ViewModel = RepairTools },
            new NavigationItem { Title = "History", Glyph = "\uE81C", ViewModel = History },
            new NavigationItem { Title = "Settings", Glyph = "\uE713", ViewModel = Settings }
        ];

        CurrentNavigation = NavigationItems.First();
        _ = Settings.LoadAsync();
        _ = RunStartupMaintenanceIfEnabledAsync();
    }

    public override string Title => "Aegis Smart PC Optimizer";
    public DashboardViewModel Dashboard { get; }
    public SmartMaintenanceViewModel SmartMaintenance { get; }
    public HealthTimelineViewModel HealthTimeline { get; }
    public SystemReadinessViewModel SystemReadiness { get; }
    public AppProfilesViewModel AppProfiles { get; }
    public SmartAlertsViewModel SmartAlerts { get; }
    public DeepReportsViewModel DeepReports { get; }
    public OperationsEcosystemViewModel OperationsEcosystem { get; }
    public RealTimeMonitorViewModel RealTimeMonitor { get; }
    public PredictiveHealthViewModel PredictiveHealth { get; }
    public AdvancedStartupViewModel AdvancedStartup { get; }
    public ServiceIntelligenceViewModel ServiceIntelligence { get; }
    public SystemInventoryViewModel SystemInventory { get; }
    public DriverIntelligenceViewModel DriverIntelligence { get; }
    public GamingOptimizationViewModel GamingOptimization { get; }
    public PluginCenterViewModel PluginCenter { get; }
    public LocalAiRecommendationsViewModel LocalAiRecommendations { get; }
    public ScanResultsViewModel ScanResults { get; }
    public CleanupViewModel Cleanup { get; }
    public StartupViewModel Startup { get; }
    public ProcessesViewModel Processes { get; }
    public ServicesViewModel Services { get; }
    public GamingModeViewModel GamingMode { get; }
    public StorageViewModel Storage { get; }
    public RepairToolsViewModel RepairTools { get; }
    public PrivacyViewModel Privacy { get; }
    public HistoryViewModel History { get; }
    public RestoreHistoryViewModel RestoreHistory { get; }
    public DiagnosticsViewModel Diagnostics { get; }
    public SettingsViewModel Settings { get; }
    public ObservableCollection<NavigationItem> NavigationItems { get; }

    public NavigationItem? CurrentNavigation
    {
        get => _currentNavigation;
        set
        {
            if (SetProperty(ref _currentNavigation, value) && value is not null)
            {
                CurrentViewModel = value.ViewModel;
            }
        }
    }

    public ViewModelBase? CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                Dashboard.IsBusy = value;
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public async Task RunScanAsync()
    {
        IsBusy = true;
        Status = "Scanning Windows health, startup, cleanup, services, and processes...";
        try
        {
            ProgressText = "Collecting system benchmarks...";
            ProgressValue = 15;
            var report = await _scannerService.ScanAsync();
            ProgressText = "Generating trusted scan report...";
            ProgressValue = 85;
            ApplyReport(report);
            await _timelineService.RecordScanAsync(report);
            await _alertService.EvaluateAndStoreAsync(report);
            ProgressValue = 100;
            Status = $"Scan complete. Health score {report.Snapshot.HealthScore}.";
        }
        catch (Exception ex)
        {
            Status = $"Scan failed: {ex.Message}";
            MessageBox.Show(Status, "Aegis Smart Optimizer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
            ProgressText = "Ready";
            ProgressValue = 0;
        }
    }

    private async Task OptimizeSafelyAsync()
    {
        if (Cleanup.CleanupTargets.Count == 0)
        {
            var report = await _scannerService.ScanAsync();
            ApplyReport(report);
        }

        foreach (var target in Cleanup.CleanupTargets)
        {
            target.IsSelected = !target.RequiresExplicitConsent && target.RiskLevel == RiskLevel.Low;
        }

        var selected = Cleanup.CleanupTargets.Where(t => t.IsSelected).ToList();
        if (selected.Count == 0)
        {
            Status = "No low-risk cleanup actions are currently available.";
            return;
        }

        var bytes = selected.Sum(t => t.EstimatedBytes);
        var confirm = MessageBox.Show(
            $"Optimize Safely will only clear low-risk temporary/cache categories and will skip browser data. Estimated recovery: {Formatters.FormatBytes(bytes)}. Continue?",
            "Optimize Safely",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
        {
            Status = "Optimize Safely cancelled.";
            return;
        }

        IsBusy = true;
        try
        {
            var before = Dashboard.Snapshot;
            var settings = await SettingsStoreSafeAsync();
            ProgressText = settings.DryRunMode ? "Previewing safe optimization..." : "Running safe optimization...";
            ProgressValue = 35;
            var result = await _cleanupService.CleanAsync(Cleanup.CleanupTargets, allowBrowserCache: false, settings.DryRunMode);
            Status = result.Summary;
            ProgressValue = 75;
            var afterReport = await _scannerService.ScanAsync();
            afterReport.FixedItems.AddRange(result.FixedItems);
            afterReport.SkippedItems.AddRange(result.SkippedItems);
            afterReport.Warnings.AddRange(result.Warnings);
            afterReport.SpaceRecoveredBytes = result.BytesRecovered;
            ApplyReport(afterReport);
            await _timelineService.RecordScanAsync(afterReport);
            await _alertService.EvaluateAndStoreAsync(afterReport);
            Dashboard.ApplyBeforeAfter(before, afterReport.Snapshot);
            ProgressValue = 100;
        }
        finally
        {
            IsBusy = false;
            ProgressText = "Ready";
            ProgressValue = 0;
        }
    }

    private async Task<AppSettings> SettingsStoreSafeAsync()
    {
        return await _store.LoadSettingsAsync();
    }

    private async Task RunStartupMaintenanceIfEnabledAsync()
    {
        var settings = await _store.LoadSettingsAsync();
        if (!settings.SmartMaintenanceModeEnabled || !settings.AutoScanEnabled)
        {
            return;
        }

        await Task.Delay(1500);
        await RunScanAsync();
    }

    private void ApplyReport(ScanReport report)
    {
        Dashboard.ApplyReport(report);
        ScanResults.ApplyReport(report);
        Cleanup.ApplyReport(report);
        Startup.ApplyReport(report);
        Processes.ApplyReport(report);
        Services.ApplyReport(report);
    }

    private string _progressText = "Ready";
    private double _progressValue;

    public string ProgressText
    {
        get => _progressText;
        set => SetProperty(ref _progressText, value);
    }

    public double ProgressValue
    {
        get => _progressValue;
        set => SetProperty(ref _progressValue, value);
    }
}
