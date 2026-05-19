using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using AegisSmartOptimizer.Core.Contracts;
using AegisSmartOptimizer.Core.Engine;
using AegisSmartOptimizer.Core.Integration;
using AegisSmartOptimizer.Core.Ipc;
using AegisSmartOptimizer.Core.Logging;
using AegisSmartOptimizer.Core.Security;
using AegisSmartOptimizer.Core.Updates;
using AegisSmartOptimizer.Core.Visualization;
using AegisSmartOptimizer.Core.Workflows;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class OperationsEcosystemViewModel : ViewModelBase
{
    private readonly string _dataRoot;
    private readonly AegisOperationsOrchestrator _orchestrator;
    private readonly NamedPipeIpcClient _ipcClient = new();
    private readonly AegisIntegrationHub _integrationHub;
    private readonly IntegrityValidationService _integrity = new();
    private readonly SecureUpdaterService _updater = new();
    private readonly VisualizationService _visualization = new();
    private OperationsSnapshot? _lastSnapshot;
    private string _status = "Aegis operations ecosystem ready.";
    private string _coreServiceStatus = "Not checked";
    private string _lastIntegrationPath = string.Empty;

    public OperationsEcosystemViewModel()
    {
        _dataRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aegis", "SmartOptimizer");
        _orchestrator = AegisOperationsOrchestrator.CreateDefault(_dataRoot);
        _integrationHub = new AegisIntegrationHub(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Aegis", "Runtime Data"));

        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        QuickScanCommand = new AsyncRelayCommand(() => RunScanAsync(ScanMode.Quick));
        DeepScanCommand = new AsyncRelayCommand(() => RunScanAsync(ScanMode.Deep));
        GamingScanCommand = new AsyncRelayCommand(() => RunScanAsync(ScanMode.GamingReadiness));
        StabilityScanCommand = new AsyncRelayCommand(() => RunScanAsync(ScanMode.Stability));
        PingCoreServiceCommand = new AsyncRelayCommand(PingCoreServiceAsync);
        ExportIntegrationCommand = new AsyncRelayCommand(ExportIntegrationAsync);
    }

    public override string Title => "Operations Ecosystem";
    public ObservableCollection<OperationsCard> Cards { get; } = [];
    public ObservableCollection<AgentStatusRow> Agents { get; } = [];
    public ObservableCollection<ScanModeRow> ScanModes { get; } = [];
    public ObservableCollection<RuleRow> Rules { get; } = [];
    public ObservableCollection<AgentResultRow> AgentResults { get; } = [];
    public ObservableCollection<RuleResultRow> RuleResults { get; } = [];
    public ObservableCollection<WorkflowRow> Workflows { get; } = [];
    public ObservableCollection<IntegrationRow> Integrations { get; } = [];
    public ObservableCollection<SecurityRow> SecurityPosture { get; } = [];
    public ObservableCollection<UpdateRow> UpdatePosture { get; } = [];
    public ObservableCollection<HeatmapCell> AgentHeatmap { get; } = [];
    public ObservableCollection<StructuredLogEntry> RecentLogs { get; } = [];

    public ICommand RefreshCommand { get; }
    public ICommand QuickScanCommand { get; }
    public ICommand DeepScanCommand { get; }
    public ICommand GamingScanCommand { get; }
    public ICommand StabilityScanCommand { get; }
    public ICommand PingCoreServiceCommand { get; }
    public ICommand ExportIntegrationCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string CoreServiceStatus
    {
        get => _coreServiceStatus;
        set => SetProperty(ref _coreServiceStatus, value);
    }

    public string LastIntegrationPath
    {
        get => _lastIntegrationPath;
        set => SetProperty(ref _lastIntegrationPath, value);
    }

    private async Task RefreshAsync()
    {
        await _orchestrator.InitializeAsync();
        Agents.ReplaceWith(_orchestrator.Agents.Select(agent => new AgentStatusRow(agent.Kind.ToString(), agent.Name, agent.Description, agent.SupportsRollback ? "Rollback-capable" : "Advisory")));
        ScanModes.ReplaceWith(_orchestrator.ScanModes.Select(mode => new ScanModeRow(mode.ToString(), DescribeMode(mode))));
        Rules.ReplaceWith(_orchestrator.Rules.Select(rule => new RuleRow(rule.Name, $"{rule.Signal} {rule.Operator} {rule.Threshold:0.##}", string.Join(", ", rule.Actions), rule.Enabled ? "Enabled" : "Disabled", rule.Description)));

        var workflowLogger = CreateLogger();
        var workflowEngine = new RepairWorkflowEngine(workflowLogger);
        Workflows.ReplaceWith(workflowEngine.GetBuiltInWorkflows().Select(w => new WorkflowRow(w.Name, w.RequiredPrivilege, w.Steps.Count, w.Description)));

        Integrations.ReplaceWith(_integrationHub.GetEndpoints().Select(e => new IntegrationRow(e.Name, e.Enabled ? "Enabled" : "Disabled", e.LocalPath, e.Purpose)));
        UpdatePosture.ReplaceWith(BuildUpdateRows());
        SecurityPosture.ReplaceWith(await BuildSecurityRowsAsync());
        RecentLogs.ReplaceWith(await _orchestrator.ReadRecentLogsAsync(40));
        UpdateCards();
        Status = "Operations ecosystem refreshed.";
    }

    private async Task RunScanAsync(ScanMode mode)
    {
        _lastSnapshot = await _orchestrator.RunScanAsync(mode, BuildSignals());
        AgentResults.ReplaceWith(_lastSnapshot.AgentResults.Select(r => new AgentResultRow(r.AgentName, r.Mode.ToString(), r.Score, r.Findings.Count, r.Recommendations.Count, r.SupportsRollback ? "Rollback-ready" : "Advisory")));
        RuleResults.ReplaceWith(_lastSnapshot.TriggeredRules.Select(r => new RuleResultRow(r.Name, r.ObservedValue, r.ActionSummary, r.Severity.ToString())));
        AgentHeatmap.ReplaceWith(_visualization.BuildAgentHeatmap(_lastSnapshot));
        RecentLogs.ReplaceWith(await _orchestrator.ReadRecentLogsAsync(40));
        UpdateCards();
        Status = $"{mode} scan completed with ecosystem score {_lastSnapshot.OverallScore}.";
    }

    private async Task PingCoreServiceAsync()
    {
        try
        {
            var response = await _ipcClient.SendAsync("status", new { client = "AegisSmartOptimizer.UI" });
            CoreServiceStatus = response.Success ? response.Message : $"Service error: {response.Message}";
        }
        catch (Exception ex)
        {
            CoreServiceStatus = $"Service offline or not installed: {ex.Message}";
        }

        UpdateCards();
    }

    private async Task ExportIntegrationAsync()
    {
        _lastSnapshot ??= await _orchestrator.RunScanAsync(ScanMode.Quick, BuildSignals());
        LastIntegrationPath = await _integrationHub.ExportSnapshotAsync(_lastSnapshot);
        Status = "Aegis integration snapshot exported.";
    }

    private void UpdateCards()
    {
        Cards.ReplaceWith(
        [
            new OperationsCard("Core Service", CoreServiceStatus, "Named-pipe IPC separates UI from backend operations."),
            new OperationsCard("Agents", Agents.Count.ToString(), "Storage, startup, repair, services, gaming, drivers, and network."),
            new OperationsCard("Scan Modes", ScanModes.Count.ToString(), "Quick, Standard, Deep, Gaming, Stability, Startup, Thermal."),
            new OperationsCard("Rules", Rules.Count(r => r.State == "Enabled").ToString(), "Configurable thresholds queue recommendations and alerts."),
            new OperationsCard("Last Score", _lastSnapshot?.OverallScore.ToString() ?? "No scan", "Ecosystem score from agent results."),
            new OperationsCard("Logs", RecentLogs.Count.ToString(), "SQLite, JSON snapshots, and rotating text logs.")
        ]);
    }

    private IReadOnlyDictionary<string, double> BuildSignals()
    {
        var systemRoot = Path.GetPathRoot(Environment.SystemDirectory);
        var systemDrive = DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady && d.Name.Equals(systemRoot, StringComparison.OrdinalIgnoreCase));
        var diskFree = systemDrive is null || systemDrive.TotalSize == 0
            ? 0
            : (double)systemDrive.AvailableFreeSpace / systemDrive.TotalSize * 100;
        var overlayCount = Process.GetProcessesByName("Discord").Length
            + Process.GetProcessesByName("steamwebhelper").Length
            + Process.GetProcessesByName("NVIDIA Share").Length;

        return new Dictionary<string, double>
        {
            ["DiskFreePercent"] = diskFree,
            ["StartupAppCount"] = 0,
            ["RamUsagePercent"] = 0,
            ["CriticalServiceCrashes"] = 0,
            ["DiskHealthWarnings"] = 0,
            ["DriverWarningCount"] = 0,
            ["NetworkErrorCount"] = 0,
            ["IdleCpuPercent"] = 0,
            ["OverlayConflictCount"] = overlayCount,
            ["CorruptionSignals"] = 0,
            ["CpuTemperatureCelsius"] = 0
        };
    }

    private async Task<IEnumerable<SecurityRow>> BuildSecurityRowsAsync()
    {
        var rows = new List<SecurityRow>
        {
            new("Plugin Isolation", "Policy", _integrity.BuildPluginIsolationPolicy()),
            new("Crash Recovery", "Policy", _integrity.BuildCrashRecoveryPolicy()),
            new("Safe Mode Boot Option", "Planned", "Service can be started with safe-mode policy that disables plugins and queues only read-only scans."),
            new("Sandboxed Execution", "Guarded", "Repair and plugin execution are descriptor-gated; sandbox hooks are ready for future isolated hosts.")
        };

        var path = Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(path))
        {
            var attestation = await _integrity.ValidateFileAsync("AegisSmartOptimizer.UI", path);
            rows.Add(new SecurityRow("UI Integrity", attestation.HashValid ? "Hash captured" : "Warning", attestation.Message));
        }

        return rows;
    }

    private IEnumerable<UpdateRow> BuildUpdateRows()
    {
        var stable = _updater.BuildPlan("0.12.0", "0.12.1", UpdateChannel.Stable, deltaAvailable: true, signatureVerified: false);
        return
        [
            new UpdateRow(stable.Channel.ToString(), stable.CurrentVersion, stable.TargetVersion, stable.DeltaAvailable ? "Delta ready" : "Full package", stable.Summary),
            new UpdateRow("Rollback", "Previous", "Current", stable.RollbackAvailable ? "Available" : "Unavailable", "Version rollback framework keeps previous payload metadata before activation."),
            new UpdateRow("Staged Rollout", "Ring 0", "Ring N", "Supported", "Release channels can stage activation by channel and rollout percentage.")
        ];
    }

    private AegisStructuredLogger CreateLogger()
    {
        var operationsRoot = Path.Combine(_dataRoot, "Operations");
        return new AegisStructuredLogger(
        [
            new SQLiteStructuredLogStore(Path.Combine(operationsRoot, "aegis-core.db")),
            new JsonSnapshotLogStore(Path.Combine(operationsRoot, "Snapshots")),
            new RotatingFileLogStore(Path.Combine(operationsRoot, "Logs"))
        ]);
    }

    private static string DescribeMode(ScanMode mode)
    {
        return mode switch
        {
            ScanMode.Quick => "Fast health and rules pass.",
            ScanMode.Standard => "Balanced maintenance scan.",
            ScanMode.Deep => "Full agents, rules, inventory, and stability posture.",
            ScanMode.GamingReadiness => "Launch readiness, overlays, background load, and power posture.",
            ScanMode.Stability => "Crash, service, driver, disk, and repair signals.",
            ScanMode.StartupAudit => "Startup timing, grouping, and dependency analysis.",
            ScanMode.ThermalAudit => "Temperature and throttling trend posture.",
            _ => "Custom scan mode."
        };
    }
}

public sealed record OperationsCard(string Title, string Value, string Detail);
public sealed record AgentStatusRow(string Kind, string Name, string Description, string Capability);
public sealed record ScanModeRow(string Name, string Description);
public sealed record RuleRow(string Name, string Condition, string Actions, string State, string Description);
public sealed record AgentResultRow(string Agent, string Mode, int Score, int Findings, int Recommendations, string Rollback);
public sealed record RuleResultRow(string Name, double ObservedValue, string Actions, string Severity);
public sealed record WorkflowRow(string Name, string Privilege, int Steps, string Description);
public sealed record IntegrationRow(string Name, string State, string Path, string Purpose);
public sealed record SecurityRow(string Area, string State, string Detail);
public sealed record UpdateRow(string Channel, string Current, string Target, string State, string Detail);
