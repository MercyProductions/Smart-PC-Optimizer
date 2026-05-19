using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.ViewModels;

namespace AegisSmartOptimizer;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var store = new AppDataStore();
        var runner = new ProcessRunner();
        var logger = new LoggingService(store);
        var safetyPolicy = new SafetyPolicyService();
        var restore = new RestorePointService(runner, store, logger);
        var cleanup = new CleanupService(logger, store, runner, safetyPolicy);
        var startup = new StartupService(store, restore, runner, logger);
        var processes = new ProcessService(logger);
        var services = new ServicesAnalyzer(runner, logger);
        var serviceControl = new ServiceControlService(runner, store, restore, logger);
        var recommendationEngine = new RecommendationEngine();
        var reportExport = new ScanReportExportService(store);
        var scanner = new ScannerService(cleanup, startup, processes, services, recommendationEngine, runner, store, logger, reportExport, safetyPolicy);
        var repair = new WindowsRepairService(runner, logger, store);
        var power = new PowerPlanService(runner, store, logger);
        var privacy = new PrivacyService(store, restore, runner, logger);
        var rollback = new RollbackService(store, runner, logger);
        var rollbackSelfTest = new RollbackSelfTestService(store, restore, runner);
        var diagnostics = new DiagnosticsService(runner, services);
        var timeline = new HealthTimelineService(store);
        var alerts = new SmartAlertService(store);
        var smartMaintenance = new SmartMaintenanceService(scanner, timeline, alerts, store);
        var troubleshooter = new TroubleshooterIntegrationService(runner, store);
        var profiles = new AppProfileService(store, power, logger);
        var deepReports = new DeepReportService(store, scanner, troubleshooter);
        var realTimeMonitor = new RealTimeMonitoringService(store, runner, logger);
        var predictiveHealth = new PredictiveHealthService(store);
        var advancedStartup = new AdvancedStartupAnalyzerService(startup, runner);
        var serviceIntelligence = new AdvancedServiceIntelligenceService(services, runner);
        var inventory = new SystemInventoryService(runner);
        var drivers = new DriverIntelligenceService(runner);
        var advancedGaming = new AdvancedGamingOptimizationService(runner, power);
        var pluginRegistry = new PluginRegistryService(store);
        var localAi = new LocalAiRecommendationService(store, predictiveHealth);

        DataContext = new MainViewModel(
            scanner,
            cleanup,
            startup,
            processes,
            services,
            serviceControl,
            power,
            repair,
            privacy,
            diagnostics,
            reportExport,
            smartMaintenance,
            timeline,
            alerts,
            troubleshooter,
            profiles,
            deepReports,
            realTimeMonitor,
            predictiveHealth,
            advancedStartup,
            serviceIntelligence,
            inventory,
            drivers,
            advancedGaming,
            pluginRegistry,
            localAi,
            store,
            rollback,
            rollbackSelfTest);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleWindowState();
            return;
        }

        DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        ToggleWindowState();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void ToggleWindowState()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
}
