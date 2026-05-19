using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class DeepReportsViewModel : ViewModelBase
{
    private readonly DeepReportService _reportService;
    private DeepReportDescriptor? _selectedReport;
    private string _status = "Generate focused reports for support, gaming, security, startup, or storage review.";

    public DeepReportsViewModel(DeepReportService reportService)
    {
        _reportService = reportService;
        Reports.ReplaceWith(_reportService.GetDescriptors());
        GenerateCommand = new AsyncRelayCommand(GenerateAsync, () => SelectedReport is not null);
    }

    public override string Title => "Deep Reports";
    public ObservableCollection<DeepReportDescriptor> Reports { get; } = [];
    public ICommand GenerateCommand { get; }

    public DeepReportDescriptor? SelectedReport
    {
        get => _selectedReport;
        set
        {
            if (SetProperty(ref _selectedReport, value))
            {
                (GenerateCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task GenerateAsync()
    {
        if (SelectedReport is null)
        {
            return;
        }

        Status = "Generating deep report...";
        SelectedReport.LastOutputPath = await _reportService.GenerateAsync(SelectedReport.Name);
        Status = $"Report generated: {SelectedReport.LastOutputPath}";
        OnPropertyChanged(nameof(Reports));
    }
}
