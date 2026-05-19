using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class SmartMaintenanceViewModel : ViewModelBase
{
    private readonly SmartMaintenanceService _maintenanceService;
    private string _status = "Smart Maintenance suggests fixes and learns ignored items. It does not force changes.";
    private ScanReport? _lastReport;

    public SmartMaintenanceViewModel(SmartMaintenanceService maintenanceService)
    {
        _maintenanceService = maintenanceService;
        RunCommand = new AsyncRelayCommand(RunAsync);
    }

    public override string Title => "Smart Maintenance";
    public ObservableCollection<MaintenanceInsight> Insights { get; } = [];
    public ObservableCollection<SmartAlert> Alerts { get; } = [];
    public ICommand RunCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string LastHealthScore => _lastReport is null ? "No run" : _lastReport.Snapshot.HealthScore.ToString();
    public string LastScanTime => _lastReport?.CreatedAt.ToString("g") ?? "Not yet";

    private async Task RunAsync()
    {
        Status = "Running safe smart maintenance scan...";
        var result = await _maintenanceService.RunAsync();
        _lastReport = result.Report;
        Insights.ReplaceWith(result.Insights);
        Alerts.ReplaceWith(result.Alerts);
        OnPropertyChanged(nameof(LastHealthScore));
        OnPropertyChanged(nameof(LastScanTime));
        Status = $"Smart Maintenance complete: {Insights.Count} insight(s), {Alerts.Count} open alert(s).";
    }
}
