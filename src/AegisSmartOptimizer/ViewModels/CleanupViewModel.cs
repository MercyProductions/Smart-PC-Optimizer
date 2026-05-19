using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class CleanupViewModel : ViewModelBase
{
    private readonly CleanupService _cleanupService;
    private readonly AppDataStore _store;
    private CleanupTarget? _selectedTarget;
    private bool _allowBrowserCache;
    private string _status = "Scan cleanup categories before deleting anything.";

    public CleanupViewModel(CleanupService cleanupService, AppDataStore store)
    {
        _cleanupService = cleanupService;
        _store = store;
        ScanCommand = new AsyncRelayCommand(ScanAsync);
        PreviewSelectedCommand = new AsyncRelayCommand(PreviewSelectedAsync);
        CleanSelectedCommand = new AsyncRelayCommand(CleanSelectedAsync);
    }

    public override string Title => "Cleanup";
    public ObservableCollection<CleanupTarget> CleanupTargets { get; } = [];
    public ICommand ScanCommand { get; }
    public ICommand PreviewSelectedCommand { get; }
    public ICommand CleanSelectedCommand { get; }

    public CleanupTarget? SelectedTarget
    {
        get => _selectedTarget;
        set => SetProperty(ref _selectedTarget, value);
    }

    public bool AllowBrowserCache
    {
        get => _allowBrowserCache;
        set => SetProperty(ref _allowBrowserCache, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string SelectedSpaceText => Formatters.FormatBytes(CleanupTargets.Where(t => t.IsSelected).Sum(t => t.EstimatedBytes));

    public void ApplyReport(ScanReport report)
    {
        CleanupTargets.ReplaceWith(report.CleanupTargets);
        OnPropertyChanged(nameof(SelectedSpaceText));
        Status = $"Found {CleanupTargets.Count} cleanup category/categories.";
    }

    private async Task ScanAsync()
    {
        Status = "Scanning cleanup locations...";
        CleanupTargets.ReplaceWith(await _cleanupService.ScanAsync(includeBrowserCaches: true));
        OnPropertyChanged(nameof(SelectedSpaceText));
        Status = $"Found {CleanupTargets.Count} cleanup category/categories. Review the file preview before cleaning.";
    }

    private async Task CleanSelectedAsync()
    {
        var selected = CleanupTargets.Where(t => t.IsSelected).ToList();
        if (selected.Count == 0)
        {
            Status = "Nothing selected.";
            return;
        }

        var hasBrowser = selected.Any(t => t.RequiresExplicitConsent);
        if (hasBrowser && !AllowBrowserCache)
        {
            Status = "Browser cache is selected but explicit browser consent is off.";
            return;
        }

        var message = $"Aegis will delete only files listed in selected safe categories. Estimated recovery: {Formatters.FormatBytes(selected.Sum(t => t.EstimatedBytes))}. Continue?";
        if (MessageBox.Show(message, "Confirm Safe Cleanup", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Status = "Cleanup cancelled.";
            return;
        }

        var settings = await _store.LoadSettingsAsync();
        var result = await _cleanupService.CleanAsync(CleanupTargets, AllowBrowserCache, settings.DryRunMode);
        Status = result.Summary;
        await ScanAsync();
    }

    private async Task PreviewSelectedAsync()
    {
        var result = await _cleanupService.PreviewAsync(CleanupTargets, AllowBrowserCache);
        Status = result.Summary;
    }
}
