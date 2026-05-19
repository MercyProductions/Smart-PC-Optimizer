using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Utilities;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace AegisSmartOptimizer.ViewModels;

public sealed class DashboardViewModel : ViewModelBase
{
    private readonly Func<Task> _scanNow;
    private readonly Func<Task> _optimizeSafely;
    private HealthSnapshot _snapshot = new();
    private bool _isBusy;

    public DashboardViewModel(Func<Task> scanNow, Func<Task> optimizeSafely)
    {
        _scanNow = scanNow;
        _optimizeSafely = optimizeSafely;
        ScanNowCommand = new AsyncRelayCommand(async () => await _scanNow());
        OptimizeSafelyCommand = new AsyncRelayCommand(async () => await _optimizeSafely());
        QuickCleanupCommand = OptimizeSafelyCommand;
        PerformanceSeries =
        [
            new LineSeries<double> { Name = "CPU", Values = [86, 66, 62, 76, 64, 81, 72, 74], Fill = null, GeometrySize = 4, Stroke = new SolidColorPaint(SKColor.Parse("#4DA3FF"), 3) },
            new LineSeries<double> { Name = "RAM", Values = [48, 44, 49, 46, 52, 43, 50, 45], Fill = null, GeometrySize = 4, Stroke = new SolidColorPaint(SKColor.Parse("#9B5CFF"), 3) },
            new LineSeries<double> { Name = "Disk", Values = [28, 25, 24, 26, 22, 21, 24, 27], Fill = null, GeometrySize = 4, Stroke = new SolidColorPaint(SKColor.Parse("#58E6FF"), 3) }
        ];
        TimelineXAxes =
        [
            new Axis { Labels = ["May 14", "May 15", "May 16", "May 17", "May 18", "May 19", "May 20", "Now"], LabelsPaint = new SolidColorPaint(SKColor.Parse("#AAB4C0")), SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#1F2A38")) }
        ];
        TimelineYAxes =
        [
            new Axis { MinLimit = 0, MaxLimit = 100, Labeler = value => $"{value:0}%", LabelsPaint = new SolidColorPaint(SKColor.Parse("#AAB4C0")), SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#1F2A38")) }
        ];
        RefreshCards();
    }

    public override string Title => "Dashboard";
    public ObservableCollection<MetricCard> MetricCards { get; } = [];
    public ObservableCollection<MetricCard> BeforeAfterCards { get; } = [];
    public ObservableCollection<MetricCard> OptimizationSummary { get; } = [];
    public ObservableCollection<MetricCard> CleanupOpportunities { get; } = [];
    public ObservableCollection<MetricCard> RecentActions { get; } = [];
    public ObservableCollection<MetricCard> RecommendationCards { get; } = [];
    public ObservableCollection<Recommendation> Recommendations { get; } = [];
    public ICommand ScanNowCommand { get; }
    public ICommand OptimizeSafelyCommand { get; }
    public ICommand QuickCleanupCommand { get; }
    public IReadOnlyList<ISeries> PerformanceSeries { get; }
    public Axis[] TimelineXAxes { get; }
    public Axis[] TimelineYAxes { get; }

    public HealthSnapshot Snapshot
    {
        get => _snapshot;
        private set
        {
            if (SetProperty(ref _snapshot, value))
            {
                OnPropertyChanged(nameof(HealthScoreText));
                OnPropertyChanged(nameof(HealthCaption));
                OnPropertyChanged(nameof(LastScanText));
                OnPropertyChanged(nameof(RecoverableSpaceText));
                OnPropertyChanged(nameof(IssuesFoundText));
                OnPropertyChanged(nameof(StartupImpactText));
                OnPropertyChanged(nameof(BackgroundAppsText));
                RefreshCards();
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public string HealthScoreText => $"{Snapshot.HealthScore}";
    public string HealthCaption => Snapshot.HealthScore >= 90 ? "Healthy" : Snapshot.HealthScore >= 75 ? "Review" : "Needs Care";
    public string LastScanText => Snapshot.LastScanTime?.ToString("g") ?? "No scan yet";
    public string RecoverableSpaceText => Formatters.FormatBytes(Snapshot.EstimatedRecoverableBytes);
    public string IssuesFoundText => $"{Recommendations.Count}";
    public string StartupImpactText => Snapshot.StartupImpact;
    public string BackgroundAppsText => Snapshot.BackgroundProcessCount > 0 ? $"{Snapshot.BackgroundProcessCount}" : "Not scanned";

    public void ApplyReport(ScanReport report)
    {
        Snapshot = report.Snapshot;
        Recommendations.ReplaceWith(report.Recommendations);
        OnPropertyChanged(nameof(IssuesFoundText));
        RefreshCards();
    }

    public void ApplyBeforeAfter(HealthSnapshot before, HealthSnapshot after)
    {
        BeforeAfterCards.ReplaceWith([
            new MetricCard { Title = "Health", Value = $"{before.HealthScore} -> {after.HealthScore}", Detail = "Before / after optimization", Status = "Comparison" },
            new MetricCard { Title = "Recoverable Space", Value = $"{Formatters.FormatBytes(before.EstimatedRecoverableBytes)} -> {Formatters.FormatBytes(after.EstimatedRecoverableBytes)}", Detail = "Cleanup opportunity after action", Status = "Comparison" },
            new MetricCard { Title = "Startup Apps", Value = $"{before.StartupAppCount} -> {after.StartupAppCount}", Detail = "Startup entry count", Status = "Comparison" },
            new MetricCard { Title = "Background Load", Value = $"{before.BackgroundProcessCount} -> {after.BackgroundProcessCount}", Detail = "Notable resource processes", Status = "Comparison" }
        ]);
    }

    private void RefreshCards()
    {
        MetricCards.ReplaceWith([
            new MetricCard { Title = "CPU Usage", Value = $"{Snapshot.CpuUsagePercent:0.#}%", Detail = Snapshot.CpuUsagePercent > 80 ? "High" : "Good", Status = "CPU" },
            new MetricCard { Title = "RAM Usage", Value = $"{Snapshot.MemoryUsagePercent:0.#}%", Detail = Snapshot.MemoryUsagePercent > 85 ? "High" : "Good", Status = "Memory" },
            new MetricCard { Title = "Disk Usage", Value = $"{Snapshot.DiskUsagePercent:0.#}%", Detail = Snapshot.StorageStatus, Status = "Disk" },
            new MetricCard { Title = "Startup Impact", Value = Snapshot.StartupImpact, Detail = "Manage", Status = "Startup" },
            new MetricCard { Title = "Storage", Value = Formatters.FormatBytes(Snapshot.SystemDriveFreeBytes), Detail = "Free", Status = "Storage" },
            new MetricCard { Title = "System Stability", Value = $"{Math.Max(0, 100 - Snapshot.CriticalEventCount * 6)}%", Detail = Snapshot.CriticalEventCount == 0 ? "Excellent" : "Review", Status = "Stability" }
        ]);

        OptimizationSummary.ReplaceWith([
            new MetricCard { Title = "Startup Items", Value = $"{Snapshot.StartupAppCount}", Detail = "items reviewed", Status = Snapshot.StartupImpact },
            new MetricCard { Title = "Temporary Files", Value = Formatters.FormatBytes(Snapshot.EstimatedRecoverableBytes), Detail = "detected", Status = "Review" },
            new MetricCard { Title = "Background Load", Value = Snapshot.BackgroundProcessLoad, Detail = $"{Snapshot.BackgroundProcessCount} apps", Status = "Good" },
            new MetricCard { Title = "Disk Health", Value = Snapshot.StorageStatus, Detail = "SMART advisory only", Status = "Healthy" },
            new MetricCard { Title = "Windows Update", Value = "Windows", Detail = Snapshot.WindowsUpdateStatus, Status = "Good" },
            new MetricCard { Title = "Security Status", Value = "Defender", Detail = Snapshot.SecurityStatus, Status = "Good" }
        ]);

        CleanupOpportunities.ReplaceWith([
            new MetricCard { Title = "Temporary Files", Value = Formatters.FormatBytes(Math.Max(0, Snapshot.EstimatedRecoverableBytes / 2)), Detail = "Review", Status = "Cleanup" },
            new MetricCard { Title = "Windows Cache", Value = Formatters.FormatBytes(Math.Max(0, Snapshot.EstimatedRecoverableBytes / 5)), Detail = "Review", Status = "Cleanup" },
            new MetricCard { Title = "Recycle Bin", Value = Formatters.FormatBytes(Math.Max(0, Snapshot.EstimatedRecoverableBytes / 9)), Detail = "Preview", Status = "Cleanup" },
            new MetricCard { Title = "Browser Cache", Value = "Ask first", Detail = "Consent required", Status = "Privacy" }
        ]);

        RecentActions.ReplaceWith([
            new MetricCard { Title = "Smart Scan", Value = Snapshot.LastScanTime?.ToString("g") ?? "Pending", Detail = "Scan history", Status = "History" },
            new MetricCard { Title = "Cleanup", Value = "Dry-run", Detail = "Preview-first mode", Status = "Safe" },
            new MetricCard { Title = "Startup", Value = "Rollback-ready", Detail = "Disable only", Status = "Safe" },
            new MetricCard { Title = "Restore", Value = "Available", Detail = "Rollback center", Status = "Recovery" }
        ]);

        RecommendationCards.ReplaceWith(Recommendations.Take(4).Select(item => new MetricCard
        {
            Title = item.Problem,
            Value = item.FixGroup,
            Detail = item.WhyItMatters,
            Status = item.SuggestedFix
        }));

        if (RecommendationCards.Count == 0)
        {
            RecommendationCards.ReplaceWith([
                new MetricCard { Title = "Reduce Startup Impact", Value = "Suggested", Detail = "Review unnecessary startup programs to speed boot time.", Status = "Review Startup Items" },
                new MetricCard { Title = "Free Up More Space", Value = "Safe", Detail = "Review cache categories before cleanup.", Status = "View Cleanup" },
                new MetricCard { Title = "Optimize for Gaming", Value = "Optional", Detail = "Enable reversible gaming profile when needed.", Status = "Enable Gaming Mode" },
                new MetricCard { Title = "Schedule Smart Scans", Value = "Optional", Detail = "Use reminders, not hidden auto-cleaning.", Status = "Configure Schedule" }
            ]);
        }
    }
}
