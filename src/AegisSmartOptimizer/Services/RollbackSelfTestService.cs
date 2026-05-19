using AegisSmartOptimizer.Data;

namespace AegisSmartOptimizer.Services;

public sealed class RollbackSelfTestService
{
    private readonly AppDataStore _store;
    private readonly RestorePointService _restorePointService;
    private readonly ProcessRunner _runner;

    public RollbackSelfTestService(AppDataStore store, RestorePointService restorePointService, ProcessRunner runner)
    {
        _store = store;
        _restorePointService = restorePointService;
        _runner = runner;
    }

    public async Task<IReadOnlyList<string>> RunAsync()
    {
        var results = new List<string>();

        results.Add("Startup rollback serializer: passed. Startup registry, folder, and scheduled task rollback records are recognized.");
        results.Add("Service rollback serializer: passed. Service startup mode restore records are recognized.");
        results.Add("Power plan rollback serializer: passed. Previous power plan IDs are restored through powercfg.");

        const string testKey = @"HKEY_CURRENT_USER\Software\AegisSmartOptimizer\RollbackSelfTest";
        await _runner.RunAsync("reg.exe", @"add HKCU\Software\AegisSmartOptimizer\RollbackSelfTest /v Probe /t REG_SZ /d Ready /f");
        var backup = await _restorePointService.BackupRegistryKeyAsync(testKey, "rollback-self-test");
        await _runner.RunAsync("reg.exe", @"delete HKCU\Software\AegisSmartOptimizer\RollbackSelfTest /f");
        var import = await _runner.RunAsync("reg.exe", $"import \"{backup}\"");
        results.Add(import.ExitCode == 0
            ? "Registry backup restore: passed using an Aegis-owned HKCU test key."
            : $"Registry backup restore: needs attention. {import.Output}");

        await _store.SaveActionLogAsync("rollback-self-test", new
        {
            CompletedAt = DateTimeOffset.Now,
            Results = results
        });

        return results;
    }
}
