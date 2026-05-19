using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class RealTimeMonitorViewModel : ViewModelBase
{
    private readonly RealTimeMonitoringService _monitoringService;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(5) };
    private SystemTelemetrySnapshot _current = new();
    private string _status = "Live monitoring is local and read-only.";
    private bool _isRunning;

    public RealTimeMonitorViewModel(RealTimeMonitoringService monitoringService)
    {
        _monitoringService = monitoringService;
        _timer.Tick += async (_, _) => await CaptureAsync();
        CaptureCommand = new AsyncRelayCommand(CaptureAsync);
        ToggleCommand = new RelayCommand(Toggle);
    }

    public override string Title => "Real-Time Monitor";
    public ObservableCollection<SystemTelemetrySnapshot> History { get; } = [];
    public ICommand CaptureCommand { get; }
    public ICommand ToggleCommand { get; }

    public SystemTelemetrySnapshot Current
    {
        get => _current;
        set => SetProperty(ref _current, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        set => SetProperty(ref _isRunning, value);
    }

    private async Task CaptureAsync()
    {
        Current = await _monitoringService.CaptureAsync();
        History.ReplaceWith(await _monitoringService.LoadHistoryAsync(40));
        Status = $"Captured telemetry at {Current.CreatedAt:T}.";
    }

    private void Toggle()
    {
        if (_timer.IsEnabled)
        {
            _timer.Stop();
            IsRunning = false;
            Status = "Live monitoring paused.";
            return;
        }

        _timer.Start();
        IsRunning = true;
        Status = "Live monitoring running at 5-second intervals.";
    }
}
