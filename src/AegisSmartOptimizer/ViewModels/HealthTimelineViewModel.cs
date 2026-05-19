using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class HealthTimelineViewModel : ViewModelBase
{
    private readonly HealthTimelineService _timelineService;
    private string _status = "Timeline updates after scans and Smart Maintenance runs.";

    public HealthTimelineViewModel(HealthTimelineService timelineService)
    {
        _timelineService = timelineService;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }

    public override string Title => "Health Timeline";
    public ObservableCollection<HealthTimelinePoint> Points { get; } = [];
    public ICommand RefreshCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public async Task RefreshAsync()
    {
        Points.ReplaceWith(await _timelineService.LoadRecentAsync(60));
        Status = $"Loaded {Points.Count} timeline point(s).";
    }
}
