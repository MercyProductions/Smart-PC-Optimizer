using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class GamingOptimizationViewModel : ViewModelBase
{
    private readonly AdvancedGamingOptimizationService _service;
    private readonly AppDataStore _store;
    private string _status = "Advanced Gaming Optimization is advisory until you approve Clean Launch Mode.";

    public GamingOptimizationViewModel(AdvancedGamingOptimizationService service, AppDataStore store)
    {
        _service = service;
        _store = store;
        AnalyzeCommand = new AsyncRelayCommand(AnalyzeAsync);
        CleanLaunchCommand = new AsyncRelayCommand(CleanLaunchAsync);
    }

    public override string Title => "Gaming Intelligence";
    public ObservableCollection<GamingOptimizationFinding> Findings { get; } = [];
    public ICommand AnalyzeCommand { get; }
    public ICommand CleanLaunchCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task AnalyzeAsync()
    {
        Findings.ReplaceWith(await _service.AnalyzeAsync());
        Status = $"Generated {Findings.Count} gaming optimization finding(s).";
    }

    private async Task CleanLaunchAsync()
    {
        if (MessageBox.Show("Enable Clean Launch Mode? Aegis may switch power profile but will not close apps automatically.", "Aegis Clean Launch Mode", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Status = "Clean Launch Mode cancelled.";
            return;
        }

        var settings = await _store.LoadSettingsAsync();
        Status = await _service.EnableCleanLaunchModeAsync(settings.DryRunMode);
    }
}
