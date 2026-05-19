using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class AdvancedStartupViewModel : ViewModelBase
{
    private readonly AdvancedStartupAnalyzerService _service;
    private string _status = "Advanced startup analysis maps groups, timing estimates, and delay candidates.";

    public AdvancedStartupViewModel(AdvancedStartupAnalyzerService service)
    {
        _service = service;
        AnalyzeCommand = new AsyncRelayCommand(AnalyzeAsync);
    }

    public override string Title => "Deep Startup";
    public ObservableCollection<StartupAnalysisItem> Items { get; } = [];
    public ICommand AnalyzeCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task AnalyzeAsync()
    {
        Items.ReplaceWith(await _service.AnalyzeAsync());
        Status = $"Analyzed {Items.Count} startup item(s).";
    }
}
