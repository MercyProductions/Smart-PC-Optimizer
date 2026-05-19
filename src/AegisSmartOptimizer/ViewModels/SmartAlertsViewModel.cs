using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class SmartAlertsViewModel : ViewModelBase
{
    private readonly SmartAlertService _alertService;
    private SmartAlert? _selectedAlert;
    private string _status = "Smart Alerts are advisory and never auto-fix without approval.";

    public SmartAlertsViewModel(SmartAlertService alertService)
    {
        _alertService = alertService;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        AcknowledgeCommand = new AsyncRelayCommand(AcknowledgeAsync, () => SelectedAlert is not null);
    }

    public override string Title => "Smart Alerts";
    public ObservableCollection<SmartAlert> Alerts { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand AcknowledgeCommand { get; }

    public SmartAlert? SelectedAlert
    {
        get => _selectedAlert;
        set
        {
            if (SetProperty(ref _selectedAlert, value))
            {
                (AcknowledgeCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public async Task RefreshAsync()
    {
        Alerts.ReplaceWith(await _alertService.LoadOpenAlertsAsync());
        Status = $"Loaded {Alerts.Count} open alert(s).";
    }

    private async Task AcknowledgeAsync()
    {
        if (SelectedAlert is null)
        {
            return;
        }

        await _alertService.AcknowledgeAsync(SelectedAlert);
        await RefreshAsync();
    }
}
