using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Cloud;

public sealed class CloudOptionalService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public CloudOptionalService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string SettingsFile => Path.Combine(_paths.Settings, "cloud-optional.json");

    public async Task<AegisCloudOptionalSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<AegisCloudOptionalSettings>(SettingsFile, cancellationToken)
            ?? new AegisCloudOptionalSettings(false, false, false, false, "None", "Offline mode. All features remain local.");
    }

    public Task SaveAsync(AegisCloudOptionalSettings settings, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return _store.WriteAsync(SettingsFile, settings, cancellationToken);
    }

    public AegisCloudOptionalSettings BuildOfflineDefault()
    {
        return new AegisCloudOptionalSettings(false, false, false, false, "None", "Cloud features disabled by default. Local platform fully functional.");
    }
}
