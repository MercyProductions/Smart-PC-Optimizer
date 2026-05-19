using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class ServicesViewModel : ViewModelBase
{
    private readonly ServicesAnalyzer _servicesAnalyzer;
    private readonly ServiceControlService _serviceControlService;
    private readonly AppDataStore _store;
    private ServiceItem? _selectedService;
    private string _status = "Aegis recommends service changes but does not disable Microsoft services automatically.";

    public ServicesViewModel(ServicesAnalyzer servicesAnalyzer, ServiceControlService serviceControlService, AppDataStore store)
    {
        _servicesAnalyzer = servicesAnalyzer;
        _serviceControlService = serviceControlService;
        _store = store;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        SetManualCommand = new AsyncRelayCommand(SetManualAsync, () => SelectedService is not null);
    }

    public override string Title => "Services";
    public ObservableCollection<ServiceItem> Services { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand SetManualCommand { get; }

    public ServiceItem? SelectedService
    {
        get => _selectedService;
        set
        {
            if (SetProperty(ref _selectedService, value))
            {
                (SetManualCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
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
        Services.ReplaceWith(report.ServiceItems);
        Status = $"Loaded {Services.Count} service recommendation(s).";
    }

    private async Task RefreshAsync()
    {
        Services.ReplaceWith(await _servicesAnalyzer.AnalyzeAsync());
        Status = $"Loaded {Services.Count} service recommendation(s).";
    }

    private async Task SetManualAsync()
    {
        if (SelectedService is null)
        {
            return;
        }

        if (SelectedService.IsMicrosoftService)
        {
            Status = "Aegis blocked Microsoft service changes.";
            return;
        }

        var settings = await _store.LoadSettingsAsync();
        var confirm = MessageBox.Show(
            $"Change '{SelectedService.DisplayName}' startup mode to Manual? This creates a rollback record.",
            "Aegis Service Warning",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            Status = "Service change cancelled.";
            return;
        }

        Status = await _serviceControlService.SetStartupModeAsync(
            SelectedService,
            "Manual",
            settings.CreateRestorePointBeforeChanges,
            settings.DryRunMode);

        await RefreshAsync();
    }
}
