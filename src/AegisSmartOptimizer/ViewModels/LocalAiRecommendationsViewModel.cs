using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class LocalAiRecommendationsViewModel : ViewModelBase
{
    private readonly LocalAiRecommendationService _service;
    private readonly ScannerService _scannerService;
    private string _status = "Local AI recommendations use rules and pattern history only. No cloud APIs.";

    public LocalAiRecommendationsViewModel(LocalAiRecommendationService service, ScannerService scannerService)
    {
        _service = service;
        _scannerService = scannerService;
        RankCommand = new AsyncRelayCommand(RankAsync);
        ScanAndRankCommand = new AsyncRelayCommand(ScanAndRankAsync);
    }

    public override string Title => "Local AI Recommendations";
    public ObservableCollection<Recommendation> Recommendations { get; } = [];
    public ICommand RankCommand { get; }
    public ICommand ScanAndRankCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task RankAsync()
    {
        Recommendations.ReplaceWith(await _service.RankAsync());
        Status = $"Ranked {Recommendations.Count} local pattern recommendation(s).";
    }

    private async Task ScanAndRankAsync()
    {
        var report = await _scannerService.ScanAsync();
        Recommendations.ReplaceWith(await _service.RankAsync(report));
        Status = $"Scanned and ranked {Recommendations.Count} recommendation(s).";
    }
}
