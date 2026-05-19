using System.Diagnostics;
using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Snapshots;

public sealed class SystemSnapshotService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public SystemSnapshotService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string SnapshotsFile => Path.Combine(_paths.Snapshots, "system-snapshots.json");
    private string DiffsFile => Path.Combine(_paths.Snapshots, "snapshot-diffs.json");

    public async Task<AegisSystemSnapshot> CaptureAsync(
        IReadOnlyDictionary<string, double> signals,
        IEnumerable<AegisModuleRuntimeState> modules,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var snapshot = new AegisSystemSnapshot(
            Guid.NewGuid().ToString("N"),
            DateTimeOffset.Now,
            [AegisSnapshotArea.StartupState, AegisSnapshotArea.Services, AegisSnapshotArea.RunningProcesses, AegisSnapshotArea.InstalledDrivers, AegisSnapshotArea.OptimizationState],
            new Dictionary<string, string>
            {
                ["StartupAppCount"] = Value(signals, "StartupAppCount").ToString("0"),
                ["StartupSlowdownSeconds"] = Value(signals, "StartupSlowdownSeconds").ToString("0.#"),
                ["BootTimeSeconds"] = Value(signals, "BootTimeSeconds").ToString("0.#")
            },
            new Dictionary<string, string>
            {
                ["CriticalServiceCrashes"] = Value(signals, "CriticalServiceCrashes").ToString("0"),
                ["ServiceCorruptionSignals"] = Value(signals, "ServiceCorruptionSignals").ToString("0")
            },
            CaptureProcesses(),
            new Dictionary<string, string>
            {
                ["DriverWarningCount"] = Value(signals, "DriverWarningCount").ToString("0"),
                ["GpuApiWarningCount"] = Value(signals, "GpuApiWarningCount").ToString("0")
            },
            modules.ToDictionary(module => module.ModuleId, module => $"{module.State} {module.Version}", StringComparer.OrdinalIgnoreCase));

        var snapshots = (await LoadSnapshotsAsync(100, cancellationToken)).ToList();
        var previous = snapshots.FirstOrDefault();
        snapshots.Insert(0, snapshot);
        await _store.WriteAsync(SnapshotsFile, snapshots.Take(100).ToList(), cancellationToken);

        if (previous is not null)
        {
            var diff = Compare(previous, snapshot);
            var diffs = (await LoadDiffsAsync(cancellationToken)).ToList();
            diffs.Insert(0, diff);
            await _store.WriteAsync(DiffsFile, diffs.Take(100).ToList(), cancellationToken);
        }

        return snapshot;
    }

    public async Task<IReadOnlyList<AegisSystemSnapshot>> LoadSnapshotsAsync(int count = 30, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var snapshots = await _store.ReadAsync<List<AegisSystemSnapshot>>(SnapshotsFile, cancellationToken) ?? [];
        return snapshots.OrderByDescending(item => item.CreatedAt).Take(count).ToList();
    }

    public async Task<IReadOnlyList<AegisSnapshotDiff>> LoadDiffsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<List<AegisSnapshotDiff>>(DiffsFile, cancellationToken) ?? [];
    }

    private static AegisSnapshotDiff Compare(AegisSystemSnapshot previous, AegisSystemSnapshot current)
    {
        var oldFlat = Flatten(previous);
        var newFlat = Flatten(current);
        var added = newFlat.Keys.Except(oldFlat.Keys).Take(25).ToList();
        var removed = oldFlat.Keys.Except(newFlat.Keys).Take(25).ToList();
        var changed = newFlat.Keys.Intersect(oldFlat.Keys)
            .Where(key => !string.Equals(newFlat[key], oldFlat[key], StringComparison.Ordinal))
            .Select(key => $"{key}: {oldFlat[key]} -> {newFlat[key]}")
            .Take(25)
            .ToList();

        var summary = added.Count == 0 && removed.Count == 0 && changed.Count == 0
            ? "No meaningful drift since previous snapshot."
            : $"{added.Count} added, {removed.Count} removed, {changed.Count} changed.";

        return new AegisSnapshotDiff(Guid.NewGuid().ToString("N"), previous.Id, current.Id, DateTimeOffset.Now, added, removed, changed, summary);
    }

    private static Dictionary<string, string> Flatten(AegisSystemSnapshot snapshot)
    {
        return snapshot.StartupState.Select(item => Key("startup", item))
            .Concat(snapshot.Services.Select(item => Key("service", item)))
            .Concat(snapshot.RunningProcesses.Select(item => Key("process", item)))
            .Concat(snapshot.InstalledDrivers.Select(item => Key("driver", item)))
            .Concat(snapshot.OptimizationState.Select(item => Key("optimization", item)))
            .ToDictionary(item => item.Key, item => item.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static KeyValuePair<string, string> Key(string prefix, KeyValuePair<string, string> item)
    {
        return new KeyValuePair<string, string>($"{prefix}.{item.Key}", item.Value);
    }

    private static IReadOnlyDictionary<string, string> CaptureProcesses()
    {
        try
        {
            return Process.GetProcesses()
                .GroupBy(process => SafeName(process), StringComparer.OrdinalIgnoreCase)
                .Where(group => !string.IsNullOrWhiteSpace(group.Key))
                .OrderByDescending(group => group.Count())
                .Take(40)
                .ToDictionary(group => group.Key, group => group.Count().ToString(), StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new Dictionary<string, string> { ["capture"] = "Process snapshot unavailable." };
        }
    }

    private static string SafeName(Process process)
    {
        try
        {
            return process.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
