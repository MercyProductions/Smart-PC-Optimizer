using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class ScanResultsViewModel : ViewModelBase
{
    private readonly Func<Task> _scanNow;
    private readonly ScannerService _scannerService;
    private readonly ScanReportExportService _reportExportService;
    private ScanReport? _currentReport;
    private bool _isScanning;
    private string _summary = "Run a scan to populate detailed findings.";

    public ScanResultsViewModel(Func<Task> scanNow, ScannerService scannerService, ScanReportExportService reportExportService)
    {
        _scanNow = scanNow;
        _scannerService = scannerService;
        _reportExportService = reportExportService;
        RunScanCommand = new AsyncRelayCommand(async () => await _scanNow());
        RunDeepHealthChecksCommand = new AsyncRelayCommand(RunDeepChecksAsync);
        ExportTextCommand = new AsyncRelayCommand(ExportTextAsync, () => _currentReport is not null);
        ExportJsonCommand = new AsyncRelayCommand(ExportJsonAsync, () => _currentReport is not null);
        ExportPdfCommand = new AsyncRelayCommand(ExportPdfAsync, () => _currentReport is not null);
    }

    public override string Title => "Smart Scan";
    public ObservableCollection<Recommendation> Recommendations { get; } = [];
    public ObservableCollection<MetricCard> ScanStages { get; } =
    [
        new MetricCard { Title = "System health", Detail = "CPU, RAM, disk, update, security", Value = "Ready", Status = "Queued" },
        new MetricCard { Title = "Storage cleanup", Detail = "Temp files, cache, crash dumps", Value = "Ready", Status = "Queued" },
        new MetricCard { Title = "Startup entries", Detail = "Run keys, folders, scheduled tasks", Value = "Ready", Status = "Queued" },
        new MetricCard { Title = "Services", Detail = "Failed/stopped auto-start services", Value = "Ready", Status = "Queued" },
        new MetricCard { Title = "Processes", Detail = "High CPU, RAM, disk load", Value = "Ready", Status = "Queued" },
        new MetricCard { Title = "Event Viewer", Detail = "Recent critical errors", Value = "Ready", Status = "Queued" },
        new MetricCard { Title = "Repair checks", Detail = "SFC/DISM/update guidance", Value = "Ready", Status = "Queued" },
        new MetricCard { Title = "Gaming readiness", Detail = "Overlay and profile guidance", Value = "Ready", Status = "Queued" }
    ];
    public ObservableCollection<string> ScanLog { get; } =
    [
        "[ready] Smart scan is preview-first.",
        "[safe] Aegis will not delete user documents, Downloads, Desktop, game folders, or unknown folders.",
        "[safe] Registry cleaning is not supported."
    ];
    public ICommand RunScanCommand { get; }
    public ICommand RunDeepHealthChecksCommand { get; }
    public ICommand ExportTextCommand { get; }
    public ICommand ExportJsonCommand { get; }
    public ICommand ExportPdfCommand { get; }

    public bool IsScanning
    {
        get => _isScanning;
        set => SetProperty(ref _isScanning, value);
    }

    public string Summary
    {
        get => _summary;
        set => SetProperty(ref _summary, value);
    }

    public void ApplyReport(ScanReport report)
    {
        _currentReport = report;
        Recommendations.ReplaceWith(report.Recommendations);
        Summary = $"{report.Recommendations.Count} recommendation(s) found at {report.CreatedAt:g}. Health score: {report.Snapshot.HealthScore}.";
        ScanLog.Add($"[{report.CreatedAt:g}] Scan completed with health score {report.Snapshot.HealthScore}.");
        foreach (var stage in ScanStages)
        {
            stage.Value = "Complete";
            stage.Status = "Done";
        }
        (ExportTextCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (ExportJsonCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (ExportPdfCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }

    private async Task RunDeepChecksAsync()
    {
        IsScanning = true;
        try
        {
            var extras = await _scannerService.GetExtraWindowsHealthChecksAsync();
            foreach (var recommendation in extras)
            {
                Recommendations.Add(recommendation);
            }

            Summary = extras.Count == 0
                ? "Deep checks did not find extra TRIM or recent critical event warnings."
                : $"Added {extras.Count} deep health recommendation(s).";
        }
        finally
        {
            IsScanning = false;
        }
    }

    private async Task ExportTextAsync()
    {
        if (_currentReport is null)
        {
            return;
        }

        Summary = $"TXT report exported: {await _reportExportService.ExportTextAsync(_currentReport)}";
    }

    private async Task ExportJsonAsync()
    {
        if (_currentReport is null)
        {
            return;
        }

        Summary = $"JSON report exported: {await _reportExportService.ExportJsonAsync(_currentReport)}";
    }

    private async Task ExportPdfAsync()
    {
        if (_currentReport is null)
        {
            return;
        }

        Summary = $"PDF report exported: {await _reportExportService.ExportPdfAsync(_currentReport)}";
    }
}
