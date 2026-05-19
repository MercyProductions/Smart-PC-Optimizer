using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Recovery;

public sealed class DeviceRecoveryService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public DeviceRecoveryService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string CheckpointsFile => Path.Combine(_paths.Recovery, "device-recovery-checkpoints.json");
    private string RollbackChainsFile => Path.Combine(_paths.Recovery, "rollback-chains.json");
    private string SnapshotsDirectory => Path.Combine(_paths.Recovery, "Snapshots");

    public async Task EnsureDefaultRecoveryModelAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        Directory.CreateDirectory(SnapshotsDirectory);

        var checkpoints = (await LoadCheckpointsAsync(cancellationToken)).ToList();
        if (checkpoints.Count == 0)
        {
            var snapshotPath = Path.Combine(SnapshotsDirectory, "intelligence-baseline.json");
            await _store.WriteAsync(snapshotPath, new Dictionary<string, string>
            {
                ["scope"] = "Phase 7 intelligence baseline",
                ["description"] = "Advisory snapshot for recovery chain planning. No system changes are stored here.",
                ["createdAt"] = DateTimeOffset.Now.ToString("O")
            }, cancellationToken);

            checkpoints.Add(new AegisRecoveryCheckpoint(
                "checkpoint.intelligence-baseline",
                DateTimeOffset.Now,
                "Intelligence Baseline",
                AegisRecoveryCheckpointKind.RecommendationPreview,
                "Correlation, graph, baselines, and recommendation preview state",
                snapshotPath,
                true,
                "Ready"));

            await _store.WriteAsync(CheckpointsFile, checkpoints, cancellationToken);
        }

        var chains = (await LoadRollbackChainsAsync(cancellationToken)).ToList();
        if (chains.Count == 0)
        {
            chains.Add(new AegisRollbackChain(
                "rollback.failed-optimization-recovery",
                "Failed Optimization Recovery",
                checkpoints.Select(checkpoint => checkpoint.Id).ToList(),
                "Optimization verification failed or user requests undo.",
                "Restore disabled startup entries, service startup types, previous power plan, scheduled-task states, and profile settings from recorded checkpoints.",
                "Verify services, startup state, power plan, and health score after rollback.",
                "Planned"));

            chains.Add(new AegisRollbackChain(
                "rollback.safe-recovery-mode",
                "Safe Recovery Mode",
                checkpoints.Select(checkpoint => checkpoint.Id).ToList(),
                "Aegis detects repeated failures during maintenance.",
                "Pause automation, load only safe diagnostics, and keep all repair actions confirmation-gated.",
                "Confirm platform starts with monitoring disabled and logs available.",
                "Available"));

            await _store.WriteAsync(RollbackChainsFile, chains, cancellationToken);
        }
    }

    public async Task<AegisRecoveryCheckpoint> CreateCheckpointAsync(
        string name,
        AegisRecoveryCheckpointKind kind,
        string scope,
        IReadOnlyDictionary<string, string> snapshot,
        bool safeModeCompatible,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        Directory.CreateDirectory(SnapshotsDirectory);
        var id = $"checkpoint.{Guid.NewGuid():N}";
        var snapshotPath = Path.Combine(SnapshotsDirectory, $"{id}.json");
        await _store.WriteAsync(snapshotPath, snapshot, cancellationToken);

        var checkpoint = new AegisRecoveryCheckpoint(id, DateTimeOffset.Now, name, kind, scope, snapshotPath, safeModeCompatible, "Ready");
        var checkpoints = (await LoadCheckpointsAsync(cancellationToken)).ToList();
        checkpoints.Insert(0, checkpoint);
        await _store.WriteAsync(CheckpointsFile, checkpoints.Take(200).ToList(), cancellationToken);
        return checkpoint;
    }

    public async Task<IReadOnlyList<AegisRecoveryCheckpoint>> LoadCheckpointsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<List<AegisRecoveryCheckpoint>>(CheckpointsFile, cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<AegisRollbackChain>> LoadRollbackChainsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<List<AegisRollbackChain>>(RollbackChainsFile, cancellationToken) ?? [];
    }
}
