using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class PredictiveHealthViewModel : ViewModelBase
{
    private readonly PredictiveHealthService _service;
    private string _status = "Predictive health uses local scan and telemetry history.";

    public PredictiveHealthViewModel(PredictiveHealthService service)
    {
        _service = service;
        AnalyzeCommand = new AsyncRelayCommand(AnalyzeAsync);
    }

    public override string Title => "Predictive Health";
    public ObservableCollection<PredictiveHealthFinding> Findings { get; } = [];
    public ICommand AnalyzeCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task AnalyzeAsync()
    {
        Findings.ReplaceWith(await _service.AnalyzeAsync());
        Status = $"Generated {Findings.Count} predictive finding(s).";
    }
}
