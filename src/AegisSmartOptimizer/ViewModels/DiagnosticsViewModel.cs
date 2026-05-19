using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class DiagnosticsViewModel : ViewModelBase
{
    private readonly DiagnosticsService _diagnosticsService;
    private readonly WindowsRepairService _repairService;
    private string _status = "Diagnostics mode checks core Windows health without changing settings.";
    private string _repairOutput = "Safe repair shortcut output appears here.";

    public DiagnosticsViewModel(DiagnosticsService diagnosticsService, WindowsRepairService repairService)
    {
        _diagnosticsService = diagnosticsService;
        _repairService = repairService;
        RunDiagnosticsCommand = new AsyncRelayCommand(RunDiagnosticsAsync);
        FlushDnsCommand = new AsyncRelayCommand(async () => await RunRepairAsync(_repairService.FlushDnsAsync, "Flush DNS cache?"));
        ClearUpdateCacheCommand = new AsyncRelayCommand(async () => await RunRepairAsync(_repairService.ClearWindowsUpdateCacheAsync, "Clear Windows Update download cache?"));
        SfcCommand = new AsyncRelayCommand(async () => await RunRepairAsync(_repairService.RunSfcAsync, "Run SFC scan?"));
        DismCommand = new AsyncRelayCommand(async () => await RunRepairAsync(_repairService.RunDismRestoreHealthAsync, "Run DISM RestoreHealth?"));
    }

    public override string Title => "Diagnostics";
    public ObservableCollection<DiagnosticFinding> Findings { get; } = [];
    public ICommand RunDiagnosticsCommand { get; }
    public ICommand FlushDnsCommand { get; }
    public ICommand ClearUpdateCacheCommand { get; }
    public ICommand SfcCommand { get; }
    public ICommand DismCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string RepairOutput
    {
        get => _repairOutput;
        set => SetProperty(ref _repairOutput, value);
    }

    private async Task RunDiagnosticsAsync()
    {
        Status = "Running diagnostics...";
        Findings.ReplaceWith(await _diagnosticsService.RunAsync());
        Status = $"Diagnostics completed with {Findings.Count} finding(s).";
    }

    private async Task RunRepairAsync(Func<Task<RepairCommandResult>> repair, string confirmation)
    {
        if (MessageBox.Show(confirmation, "Aegis Repair Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            RepairOutput = "Repair action cancelled.";
            return;
        }

        RepairOutput = (await repair()).Output;
    }
}
