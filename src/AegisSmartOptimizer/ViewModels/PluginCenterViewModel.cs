using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class PluginCenterViewModel : ViewModelBase
{
    private readonly PluginRegistryService _service;
    private AegisPluginDescriptor? _selectedPlugin;
    private string _status = "Plugin Center loads built-in and local manifest-based plugins.";

    public PluginCenterViewModel(PluginRegistryService service)
    {
        _service = service;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ToggleCommand = new AsyncRelayCommand(ToggleAsync, () => SelectedPlugin is not null);
    }

    public override string Title => "Plugin Center";
    public ObservableCollection<AegisPluginDescriptor> Plugins { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand ToggleCommand { get; }

    public AegisPluginDescriptor? SelectedPlugin
    {
        get => _selectedPlugin;
        set
        {
            if (SetProperty(ref _selectedPlugin, value))
            {
                (ToggleCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task RefreshAsync()
    {
        Plugins.ReplaceWith(await _service.LoadAsync());
        Status = $"Loaded {Plugins.Count} plugin descriptor(s).";
    }

    private async Task ToggleAsync()
    {
        if (SelectedPlugin is null)
        {
            return;
        }

        if (SelectedPlugin.IsBuiltIn)
        {
            Status = "Built-in safety plugins cannot be disabled.";
            return;
        }

        await _service.ToggleAsync(SelectedPlugin);
        await RefreshAsync();
    }
}
