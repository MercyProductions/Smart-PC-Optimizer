using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class GamingModeViewModel : ViewModelBase
{
    private readonly PowerPlanService _powerPlanService;
    private readonly ProcessService _processService;
    private readonly AppDataStore _store;
    private string _status = "Gaming Mode is reversible and closes only user-approved apps.";
    private string _activePowerPlan = "Unknown";
    private bool _isGamingModeEnabled;

    public GamingModeViewModel(PowerPlanService powerPlanService, ProcessService processService, AppDataStore store)
    {
        _powerPlanService = powerPlanService;
        _processService = processService;
        _store = store;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        EnableCommand = new AsyncRelayCommand(EnableAsync);
        DisableCommand = new AsyncRelayCommand(DisableAsync);
        CloseApprovedAppsCommand = new AsyncRelayCommand(CloseApprovedAppsAsync);
    }

    public override string Title => "Gaming Mode";
    public ObservableCollection<ProcessItem> CandidateProcesses { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand EnableCommand { get; }
    public ICommand DisableCommand { get; }
    public ICommand CloseApprovedAppsCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string ActivePowerPlan
    {
        get => _activePowerPlan;
        set => SetProperty(ref _activePowerPlan, value);
    }

    public bool IsGamingModeEnabled
    {
        get => _isGamingModeEnabled;
        set => SetProperty(ref _isGamingModeEnabled, value);
    }

    private async Task RefreshAsync()
    {
        ActivePowerPlan = await _powerPlanService.GetActivePlanAsync();
        CandidateProcesses.ReplaceWith((await _processService.GetHighResourceProcessesAsync([]))
            .Where(p => !p.IsSystemCritical)
            .Take(20));
        Status = "Select non-critical background apps you approve closing before enabling Gaming Mode.";
    }

    private async Task EnableAsync()
    {
        if (MessageBox.Show("Enable Gaming Mode? Aegis may change the active power plan and will create rollback data when dry-run is off.", "Aegis Gaming Mode Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Status = "Gaming Mode cancelled.";
            return;
        }

        var settings = await _store.LoadSettingsAsync();
        Status = await _powerPlanService.EnableGamingModeAsync(settings.DryRunMode);
        IsGamingModeEnabled = true;
        ActivePowerPlan = await _powerPlanService.GetActivePlanAsync();
    }

    private async Task DisableAsync()
    {
        if (MessageBox.Show("Revert Gaming Mode power plan changes?", "Aegis Gaming Mode Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Status = "Gaming Mode revert cancelled.";
            return;
        }

        Status = await _powerPlanService.RestorePreviousPowerPlanAsync();
        IsGamingModeEnabled = false;
        ActivePowerPlan = await _powerPlanService.GetActivePlanAsync();
    }

    private async Task CloseApprovedAppsAsync()
    {
        var selected = CandidateProcesses.Where(p => p.IsSelected && !p.IsSystemCritical).ToList();
        if (selected.Count == 0)
        {
            Status = "No approved background apps selected.";
            return;
        }

        if (MessageBox.Show($"Close {selected.Count} approved background app(s)? Unsaved work may be lost.", "Aegis Gaming Mode Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Status = "Close approved apps cancelled.";
            return;
        }

        var results = new List<string>();
        var settings = await _store.LoadSettingsAsync();
        foreach (var process in selected)
        {
            results.Add(await _processService.EndProcessAsync(process, settings.DryRunMode));
        }

        Status = string.Join(" ", results);
        await RefreshAsync();
    }
}
