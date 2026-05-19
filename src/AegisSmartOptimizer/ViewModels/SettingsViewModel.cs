using System.Collections.ObjectModel;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly AppDataStore _store;
    private AppSettings _settings = new();
    private string _status = "Settings are stored locally. No telemetry is sent.";
    private string _newIgnoreItem = string.Empty;

    public SettingsViewModel(AppDataStore store)
    {
        _store = store;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        AddIgnoreCommand = new RelayCommand(AddIgnore);
        RemoveIgnoreCommand = new RelayCommand(RemoveIgnore, parameter => parameter is string);
    }

    public override string Title => "Settings";
    public ObservableCollection<string> IgnoreList { get; } = [];
    public ICommand LoadCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand AddIgnoreCommand { get; }
    public ICommand RemoveIgnoreCommand { get; }

    public AppSettings Settings
    {
        get => _settings;
        set => SetProperty(ref _settings, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string NewIgnoreItem
    {
        get => _newIgnoreItem;
        set => SetProperty(ref _newIgnoreItem, value);
    }

    public async Task LoadAsync()
    {
        Settings = await _store.LoadSettingsAsync();
        IgnoreList.ReplaceWith(Settings.IgnoredProcesses);
        Status = "Settings loaded.";
    }

    private async Task SaveAsync()
    {
        Settings.IgnoredProcesses = IgnoreList.ToList();
        await _store.SaveSettingsAsync(Settings);
        Status = "Settings saved.";
    }

    private void AddIgnore()
    {
        if (string.IsNullOrWhiteSpace(NewIgnoreItem))
        {
            return;
        }

        if (!IgnoreList.Contains(NewIgnoreItem, StringComparer.OrdinalIgnoreCase))
        {
            IgnoreList.Add(NewIgnoreItem.Trim());
        }

        NewIgnoreItem = string.Empty;
    }

    private void RemoveIgnore(object? parameter)
    {
        if (parameter is string item)
        {
            IgnoreList.Remove(item);
        }
    }
}
