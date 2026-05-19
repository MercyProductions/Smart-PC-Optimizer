using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class ProcessesViewModel : ViewModelBase
{
    private readonly ProcessService _processService;
    private readonly AppDataStore _store;
    private ProcessItem? _selectedProcess;
    private string _status = "High resource processes are shown after refresh.";

    public ProcessesViewModel(ProcessService processService, AppDataStore store)
    {
        _processService = processService;
        _store = store;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        EndSelectedCommand = new AsyncRelayCommand(EndSelectedAsync, () => SelectedProcess is not null);
        IgnoreSelectedCommand = new AsyncRelayCommand(IgnoreSelectedAsync, () => SelectedProcess is not null);
    }

    public override string Title => "Processes";
    public ObservableCollection<ProcessItem> Processes { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand EndSelectedCommand { get; }
    public ICommand IgnoreSelectedCommand { get; }

    public ProcessItem? SelectedProcess
    {
        get => _selectedProcess;
        set
        {
            if (SetProperty(ref _selectedProcess, value))
            {
                (EndSelectedCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (IgnoreSelectedCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public void ApplyReport(ScanReport report)
    {
        Processes.ReplaceWith(report.ProcessItems);
        Status = $"Loaded {Processes.Count} notable process(es).";
    }

    private async Task RefreshAsync()
    {
        var settings = await _store.LoadSettingsAsync();
        Processes.ReplaceWith(await _processService.GetHighResourceProcessesAsync(settings.IgnoredProcesses));
        Status = $"Loaded {Processes.Count} notable process(es).";
    }

    private async Task EndSelectedAsync()
    {
        if (SelectedProcess is null)
        {
            return;
        }

        if (SelectedProcess.IsSystemCritical)
        {
            Status = "Aegis blocked ending a system-critical process.";
            return;
        }

        var confirm = MessageBox.Show(
            $"End '{SelectedProcess.Name}' ({SelectedProcess.ProcessId})? Unsaved work in that app may be lost.",
            "Confirm End Process",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
        {
            Status = "End process cancelled.";
            return;
        }

        var settings = await _store.LoadSettingsAsync();
        Status = await _processService.EndProcessAsync(SelectedProcess, settings.DryRunMode);
        await RefreshAsync();
    }

    private async Task IgnoreSelectedAsync()
    {
        if (SelectedProcess is null)
        {
            return;
        }

        var settings = await _store.LoadSettingsAsync();
        if (!settings.IgnoredProcesses.Contains(SelectedProcess.Name, StringComparer.OrdinalIgnoreCase))
        {
            settings.IgnoredProcesses.Add(SelectedProcess.Name);
            await _store.SaveSettingsAsync(settings);
        }

        Status = $"{SelectedProcess.Name} added to ignore list.";
        await RefreshAsync();
    }
}
