using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class ServiceIntelligenceViewModel : ViewModelBase
{
    private readonly AdvancedServiceIntelligenceService _service;
    private string _status = "Classifies services and flags failures/restart loops without auto-changing them.";

    public ServiceIntelligenceViewModel(AdvancedServiceIntelligenceService service)
    {
        _service = service;
        AnalyzeCommand = new AsyncRelayCommand(AnalyzeAsync);
    }

    public override string Title => "Service Intelligence";
    public ObservableCollection<ServiceIntelligenceItem> Items { get; } = [];
    public ICommand AnalyzeCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task AnalyzeAsync()
    {
        Items.ReplaceWith(await _service.AnalyzeAsync());
        Status = $"Classified {Items.Count} service finding(s).";
    }
}
