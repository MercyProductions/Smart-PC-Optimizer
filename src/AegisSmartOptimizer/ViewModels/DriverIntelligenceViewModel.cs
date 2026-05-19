using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class DriverIntelligenceViewModel : ViewModelBase
{
    private readonly DriverIntelligenceService _service;
    private string _status = "Driver Intelligence provides guidance only. It never downloads drivers.";

    public DriverIntelligenceViewModel(DriverIntelligenceService service)
    {
        _service = service;
        AnalyzeCommand = new AsyncRelayCommand(AnalyzeAsync);
    }

    public override string Title => "Driver Intelligence";
    public ObservableCollection<DriverFinding> Findings { get; } = [];
    public ICommand AnalyzeCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task AnalyzeAsync()
    {
        Findings.ReplaceWith(await _service.AnalyzeAsync());
        Status = $"Analyzed {Findings.Count} driver signal(s).";
    }
}
