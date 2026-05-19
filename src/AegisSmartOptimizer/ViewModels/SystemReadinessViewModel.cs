using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class SystemReadinessViewModel : ViewModelBase
{
    private readonly ScannerService _scannerService;
    private readonly TroubleshooterIntegrationService _readinessService;
    private SystemReadinessReport _report = new();
    private string _status = "Builds a unified readiness handoff for Aegis Automatic Troubleshooter.";

    public SystemReadinessViewModel(ScannerService scannerService, TroubleshooterIntegrationService readinessService)
    {
        _scannerService = scannerService;
        _readinessService = readinessService;
        RunCommand = new AsyncRelayCommand(RunAsync);
    }

    public override string Title => "System Readiness";
    public ObservableCollection<string> LaunchBlockers { get; } = [];
    public ObservableCollection<string> MissingRuntimes { get; } = [];
    public ObservableCollection<string> SecurityConflicts { get; } = [];
    public ObservableCollection<string> GameRisks { get; } = [];
    public ObservableCollection<string> HandoffPaths { get; } = [];
    public ICommand RunCommand { get; }

    public SystemReadinessReport Report
    {
        get => _report;
        set
        {
            if (SetProperty(ref _report, value))
            {
                OnPropertyChanged(nameof(ScoreText));
            }
        }
    }

    public string ScoreText => $"{Report.Score}";

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task RunAsync()
    {
        Status = "Scanning readiness signals...";
        var scan = await _scannerService.ScanAsync();
        Report = await _readinessService.BuildAndShareAsync(scan);
        LaunchBlockers.ReplaceWith(Report.LaunchBlockers);
        MissingRuntimes.ReplaceWith(Report.MissingRuntimes);
        SecurityConflicts.ReplaceWith(Report.SecurityConflicts);
        GameRisks.ReplaceWith(Report.AntiCheatAndGameRisks);
        HandoffPaths.ReplaceWith(Report.TroubleshooterHandoffPaths);
        Status = Report.Summary;
    }
}
