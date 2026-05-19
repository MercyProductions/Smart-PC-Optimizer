using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class HistoryViewModel : ViewModelBase
{
    private readonly AppDataStore _store;
    private readonly RollbackService _rollbackService;
    private RollbackRecord? _selectedRollback;
    private string _status = "History and rollback records are stored locally as JSON.";

    public HistoryViewModel(AppDataStore store, RollbackService rollbackService)
    {
        _store = store;
        _rollbackService = rollbackService;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ApplyRollbackCommand = new AsyncRelayCommand(ApplyRollbackAsync, () => SelectedRollback is not null);
        ExportHistoryCommand = new AsyncRelayCommand(ExportHistoryAsync);
    }

    public override string Title => "History";
    public ObservableCollection<HistoryRecord> History { get; } = [];
    public ObservableCollection<RollbackRecord> RollbackRecords { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand ApplyRollbackCommand { get; }
    public ICommand ExportHistoryCommand { get; }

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

    private async Task RefreshAsync()
    {
        History.ReplaceWith(await _store.LoadHistoryAsync());
        RollbackRecords.ReplaceWith((await _store.LoadRollbackRecordsAsync()).Where(r => !r.Applied));
        Status = $"Loaded {History.Count} history record(s) and {RollbackRecords.Count} pending rollback record(s).";
    }

    private async Task ApplyRollbackAsync()
    {
        if (SelectedRollback is null)
        {
            return;
        }

        var confirm = MessageBox.Show($"Apply rollback '{SelectedRollback.Name}'?", "Confirm Rollback", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            Status = "Rollback cancelled.";
            return;
        }

        Status = await _rollbackService.ApplyAsync(SelectedRollback);
        await RefreshAsync();
    }

    private async Task ExportHistoryAsync()
    {
        if (History.Count == 0 && RollbackRecords.Count == 0)
        {
            await RefreshAsync();
        }

        var report = new StringBuilder();
        report.AppendLine("Aegis Smart PC Optimizer - History and Restore Report");
        report.AppendLine($"Generated: {DateTimeOffset.Now:g}");
        report.AppendLine();
        report.AppendLine("Action History");
        foreach (var item in History)
        {
            report.AppendLine($"- [{item.CreatedAt:g}] {item.Action} ({item.Category})");
            report.AppendLine($"  Details: {item.Details}");
            report.AppendLine($"  Bytes recovered: {item.BytesRecovered}");
            report.AppendLine($"  Rollback available: {item.HasRollback}");
        }

        report.AppendLine();
        report.AppendLine("Pending Restore Records");
        foreach (var rollback in RollbackRecords)
        {
            report.AppendLine($"- [{rollback.CreatedAt:g}] {rollback.Name} ({rollback.ActionKind})");
            report.AppendLine($"  Original: {rollback.OriginalLocation}");
            report.AppendLine($"  Backup: {rollback.BackupLocation}");
        }

        var file = Path.Combine(_store.ReportPath, $"history-report-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.txt");
        await File.WriteAllTextAsync(file, report.ToString());
        Status = $"History report exported: {file}";
    }
}
