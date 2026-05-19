using System.Windows.Input;
using System.Windows;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class RepairToolsViewModel : ViewModelBase
{
    private readonly WindowsRepairService _repairService;
    private string _output = "Repair command output appears here.";

    public RepairToolsViewModel(WindowsRepairService repairService)
    {
        _repairService = repairService;
        FlushDnsCommand = new AsyncRelayCommand(async () => await RunAsync(_repairService.FlushDnsAsync, "Flush DNS cache?"));
        ResetWinsockCommand = new AsyncRelayCommand(async () => await RunAsync(_repairService.ResetWinsockAsync, "Reset Winsock? A restart may be required."));
        SfcCommand = new AsyncRelayCommand(async () => await RunAsync(_repairService.RunSfcAsync, "Run SFC scan? This can take several minutes."));
        DismCommand = new AsyncRelayCommand(async () => await RunAsync(_repairService.RunDismRestoreHealthAsync, "Run DISM RestoreHealth? This can take several minutes."));
        ClearUpdateCacheCommand = new AsyncRelayCommand(async () => await RunAsync(_repairService.ClearWindowsUpdateCacheAsync, "Clear Windows Update download cache? This stops and restarts update services."));
        RestartExplorerCommand = new AsyncRelayCommand(async () => await RunAsync(_repairService.RestartExplorerAsync, "Restart Explorer? Your taskbar and file windows may briefly close."));
        RebuildIconCacheCommand = new AsyncRelayCommand(async () => await RunAsync(_repairService.RebuildIconCacheAsync, "Rebuild icon cache? Explorer will restart."));
        CheckDiskSuggestionCommand = new RelayCommand(() => ShowResult(_repairService.CheckDiskSuggestion()));
    }

    public override string Title => "Repair Tools";
    public ICommand FlushDnsCommand { get; }
    public ICommand ResetWinsockCommand { get; }
    public ICommand SfcCommand { get; }
    public ICommand DismCommand { get; }
    public ICommand ClearUpdateCacheCommand { get; }
    public ICommand RestartExplorerCommand { get; }
    public ICommand RebuildIconCacheCommand { get; }
    public ICommand CheckDiskSuggestionCommand { get; }

    public string Output
    {
        get => _output;
        set => SetProperty(ref _output, value);
    }

    private async Task RunAsync(Func<Task<RepairCommandResult>> action, string confirmation)
    {
        if (MessageBox.Show(confirmation, "Aegis Repair Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Output = "Repair action cancelled.";
            return;
        }

        Output = "Running command...";
        ShowResult(await action());
    }

    private void ShowResult(RepairCommandResult result)
    {
        var admin = result.RequiresAdminHint ? $"{Environment.NewLine}Note: this command may require administrator rights." : string.Empty;
        Output = $"[{result.CompletedAt:g}] {result.Name} exited with code {result.ExitCode}.{admin}{Environment.NewLine}{Environment.NewLine}{result.Output}";
    }
}
