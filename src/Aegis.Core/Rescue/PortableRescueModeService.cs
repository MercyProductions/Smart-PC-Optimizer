using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Rescue;

public sealed class PortableRescueModeService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PortableRescueModeService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string RescueFile => Path.Combine(_paths.Rescue, "rescue-tools.json");

    public async Task<IReadOnlyList<AegisRescueTool>> LoadToolsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var tools = await _store.ReadAsync<List<AegisRescueTool>>(RescueFile, cancellationToken);
        if (tools is { Count: > 0 })
        {
            return tools;
        }

        tools =
        [
            new AegisRescueTool("rescue.portable-diagnostics", "Portable Diagnostics", "Runs read-only hardware, service, update, and network checks from a removable folder.", true, true, false, "AegisLauncher.exe --portable-diagnostics"),
            new AegisRescueTool("rescue.safe-mode-tools", "Safe Mode Tools", "Loads minimal diagnostics and report export when Windows is in Safe Mode.", true, true, false, "AegisLauncher.exe --safe-mode"),
            new AegisRescueTool("rescue.emergency-repair", "Emergency Repair Mode", "Queues guided repair workflows with explicit confirmation and rollback checkpoints.", true, true, true, "AegisLauncher.exe --emergency-repair"),
            new AegisRescueTool("rescue.offline-recovery", "Offline Recovery Tools", "Collects logs and creates technician reports without internet access.", true, true, true, "AegisLauncher.exe --offline-recovery")
        ];

        await _store.WriteAsync(RescueFile, tools, cancellationToken);
        return tools;
    }
}
