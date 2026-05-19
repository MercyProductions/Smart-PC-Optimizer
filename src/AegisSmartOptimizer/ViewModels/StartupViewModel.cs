using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class StartupViewModel : ViewModelBase
{
    private readonly StartupService _startupService;
    private readonly AppDataStore _store;
    private StartupItem? _selectedItem;
    private string _status = "Startup entries are disabled, not deleted.";

    public StartupViewModel(StartupService startupService, AppDataStore store)
    {
        _startupService = startupService;
        _store = store;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        DisableSelectedCommand = new AsyncRelayCommand(DisableSelectedAsync, () => SelectedItem is not null);
        EnableSelectedTaskCommand = new AsyncRelayCommand(EnableSelectedTaskAsync, () => SelectedItem is not null);
    }

    public override string Title => "Startup Manager";
    public ObservableCollection<StartupItem> StartupItems { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand DisableSelectedCommand { get; }
    public ICommand EnableSelectedTaskCommand { get; }

    public StartupItem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (SetProperty(ref _selectedItem, value))
            {
                (DisableSelectedCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (EnableSelectedTaskCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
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
        StartupItems.ReplaceWith(report.StartupItems);
        Status = $"Loaded {StartupItems.Count} startup entry/entries.";
    }

    private async Task RefreshAsync()
    {
        StartupItems.ReplaceWith(await _startupService.GetStartupItemsAsync());
        Status = $"Loaded {StartupItems.Count} startup entry/entries.";
    }

    private async Task DisableSelectedAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        if (SelectedItem.Recommendation.Contains("Microsoft", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Aegis will not auto-disable Microsoft startup items. Review the item manually if you are certain.", "Protected Startup Item", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var settings = await _store.LoadSettingsAsync();
        var confirm = MessageBox.Show(
            $"Disable startup item '{SelectedItem.Name}'? Aegis will create rollback data before changing it.",
            "Confirm Startup Change",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
        {
            Status = "Startup change cancelled.";
            return;
        }

        Status = await _startupService.DisableAsync(SelectedItem, settings.CreateRestorePointBeforeChanges, settings.DryRunMode);
        await RefreshAsync();
    }

    private async Task EnableSelectedTaskAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        if (MessageBox.Show($"Enable scheduled startup task '{SelectedItem.Name}'?", "Aegis Startup Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Status = "Enable task cancelled.";
            return;
        }

        Status = await _startupService.EnableScheduledTaskAsync(SelectedItem);
        await RefreshAsync();
    }
}
