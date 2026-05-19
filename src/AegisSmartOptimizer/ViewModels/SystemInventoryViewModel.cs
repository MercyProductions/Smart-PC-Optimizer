using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class SystemInventoryViewModel : ViewModelBase
{
    private readonly SystemInventoryService _service;
    private string _status = "Inventory is local and read-only.";

    public SystemInventoryViewModel(SystemInventoryService service)
    {
        _service = service;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }

    public override string Title => "System Inventory";
    public ObservableCollection<InventoryItem> Items { get; } = [];
    public ICommand RefreshCommand { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private async Task RefreshAsync()
    {
        Items.ReplaceWith(await _service.BuildAsync());
        Status = $"Inventoried {Items.Count} hardware/software/runtime item(s).";
    }
}
