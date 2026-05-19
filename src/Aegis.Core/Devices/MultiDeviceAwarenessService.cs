using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Devices;

public sealed class MultiDeviceAwarenessService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public MultiDeviceAwarenessService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string DevicesFile => Path.Combine(_paths.Devices, "device-awareness.json");

    public async Task<IReadOnlyList<AegisDeviceAwarenessProfile>> LoadOrCreateAsync(AegisSystemStateSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var devices = await _store.ReadAsync<List<AegisDeviceAwarenessProfile>>(DevicesFile, cancellationToken) ?? [];
        var localId = Environment.MachineName.ToLowerInvariant();
        var local = new AegisDeviceAwarenessProfile(
            localId,
            Environment.MachineName,
            "Local Windows device",
            true,
            snapshot.OverallDeviceHealth,
            DateTimeOffset.Now.ToString("g"),
            ["Gaming Stability", "Office Workstation", "Laptop Battery"],
            BuildComparisonNotes(snapshot));

        var index = devices.FindIndex(device => device.DeviceId.Equals(localId, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
        {
            devices[index] = local;
        }
        else
        {
            devices.Insert(0, local);
        }

        await _store.WriteAsync(DevicesFile, devices, cancellationToken);
        return devices;
    }

    private static IReadOnlyList<string> BuildComparisonNotes(AegisSystemStateSnapshot snapshot)
    {
        var weakScores = snapshot.Scores.Where(score => score.Score < 80).OrderBy(score => score.Score).Select(score => $"{score.Kind}: {score.Score}").Take(3).ToList();
        if (weakScores.Count == 0)
        {
            return ["This local device is currently a healthy baseline for future device comparisons."];
        }

        return weakScores.Select(score => $"Compare {score} against future devices when optional sync is enabled.").ToList();
    }
}
