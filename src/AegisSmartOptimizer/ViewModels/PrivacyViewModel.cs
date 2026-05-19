using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class PrivacyViewModel : ViewModelBase
{
    private readonly PrivacyService _privacyService;
    private readonly AppDataStore _store;
    private CleanupTarget? _selectedTarget;
    private string _status = "Optional privacy cleanup never clears saved passwords.";

    public PrivacyViewModel(PrivacyService privacyService, AppDataStore store)
    {
        _privacyService = privacyService;
        _store = store;
        ScanCommand = new AsyncRelayCommand(ScanAsync);
        CleanSelectedCommand = new AsyncRelayCommand(CleanSelectedAsync);
    }

    public override string Title => "Privacy";
    public ObservableCollection<CleanupTarget> PrivacyTargets { get; } = [];
    public ICommand ScanCommand { get; }
    public ICommand CleanSelectedCommand { get; }

    public CleanupTarget? SelectedTarget
    {
        get => _selectedTarget;
        set => SetProperty(ref _selectedTarget, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task ScanAsync()
    {
        PrivacyTargets.ReplaceWith(await _privacyService.ScanAsync());
        Status = $"Found {PrivacyTargets.Count} optional privacy category/categories.";
    }

    private async Task CleanSelectedAsync()
    {
        var selected = PrivacyTargets.Where(t => t.IsSelected).ToList();
        if (selected.Count == 0)
        {
            Status = "No privacy items selected.";
            return;
        }

        var confirm = MessageBox.Show(
            "Clear selected privacy history? Aegis will not clear saved passwords.",
            "Confirm Privacy Cleanup",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            Status = "Privacy cleanup cancelled.";
            return;
        }

        var settings = await _store.LoadSettingsAsync();
        Status = await _privacyService.CleanAsync(PrivacyTargets, settings.CreateRestorePointBeforeChanges, settings.DryRunMode);
        await ScanAsync();
    }
}
