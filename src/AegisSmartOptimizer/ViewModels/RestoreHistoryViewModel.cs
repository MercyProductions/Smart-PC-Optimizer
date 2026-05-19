using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class RestoreHistoryViewModel : ViewModelBase
{
    private readonly AppDataStore _store;
    private readonly RollbackService _rollbackService;
    private readonly RollbackSelfTestService _selfTestService;
    private RollbackRecord? _selectedRollback;
    private string _status = "Rollback history is local and only applied after confirmation.";

    public RestoreHistoryViewModel(AppDataStore store, RollbackService rollbackService, RollbackSelfTestService selfTestService)
    {
        _store = store;
        _rollbackService = rollbackService;
        _selfTestService = selfTestService;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ApplyRollbackCommand = new AsyncRelayCommand(ApplyRollbackAsync, () => SelectedRollback is not null);
        UndoLastOptimizationCommand = new AsyncRelayCommand(UndoLastOptimizationAsync);
        RunSelfTestCommand = new AsyncRelayCommand(RunSelfTestAsync);
    }

    public override string Title => "Restore History";
    public ObservableCollection<RollbackRecord> RollbackRecords { get; } = [];
    public ObservableCollection<string> SelfTestResults { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand ApplyRollbackCommand { get; }
    public ICommand UndoLastOptimizationCommand { get; }
    public ICommand RunSelfTestCommand { get; }

    public RollbackRecord? SelectedRollback
    {
        get => _selectedRollback;
        set
        {
            if (SetProperty(ref _selectedRollback, value))
            {
                (ApplyRollbackCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public async Task RefreshAsync()
    {
        RollbackRecords.ReplaceWith((await _store.LoadRollbackRecordsAsync()).Where(r => !r.Applied));
        Status = $"Loaded {RollbackRecords.Count} pending rollback record(s).";
    }

    private async Task ApplyRollbackAsync()
    {
        if (SelectedRollback is null)
        {
            return;
        }

        var confirm = MessageBox.Show($"Apply rollback '{SelectedRollback.Name}'?", "Aegis Rollback Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            Status = "Rollback cancelled.";
            return;
        }

        Status = await _rollbackService.ApplyAsync(SelectedRollback);
        await RefreshAsync();
    }

    private async Task UndoLastOptimizationAsync()
    {
        var latest = (await _store.LoadRollbackRecordsAsync()).FirstOrDefault(r => !r.Applied);
        if (latest is null)
        {
            Status = "No pending rollback records are available.";
            return;
        }

        var confirm = MessageBox.Show($"Undo last reversible optimization: '{latest.Name}'?", "Undo Last Optimization", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            Status = "Undo cancelled.";
            return;
        }

        Status = await _rollbackService.ApplyAsync(latest);
        await RefreshAsync();
    }

    private async Task RunSelfTestAsync()
    {
        if (MessageBox.Show("Run rollback self-test? Aegis will create and restore an Aegis-owned HKCU test registry key.", "Aegis Rollback Self-Test", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Status = "Rollback self-test cancelled.";
            return;
        }

        SelfTestResults.ReplaceWith(await _selfTestService.RunAsync());
        Status = "Rollback self-test completed.";
    }
}
