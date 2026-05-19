using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Reports;

public sealed class ReleaseInfrastructureService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public ReleaseInfrastructureService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string ReleaseFile => Path.Combine(_paths.Release, "release-infrastructure.json");

    public async Task<IReadOnlyList<AegisReleaseInfrastructureItem>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var items = new List<AegisReleaseInfrastructureItem>
        {
            Item(AegisReleaseChannelKind.Canary, "Version channels", "Canary ring for internal validation before beta exposure.", true),
            Item(AegisReleaseChannelKind.Beta, "Release validation", "Beta ring requires build, tests, safety scan, publish, and artifact version check.", true),
            Item(AegisReleaseChannelKind.Stable, "Update rollback", "Stable releases preserve previous payload metadata and rollback plan.", true),
            Item(AegisReleaseChannelKind.Stable, "Incremental patching", "Delta patch planning is modeled in updater contracts; activation remains verification-gated.", false),
            Item(AegisReleaseChannelKind.Stable, "Crash reporting", "Local diagnostic bundles support crash summaries without forced cloud upload.", true),
            Item(AegisReleaseChannelKind.LongTerm, "Debug symbols", "Published PDBs are retained in release folders for future symbol archive workflow.", false)
        };

        await _store.WriteAsync(ReleaseFile, items, cancellationToken);
        return items;
    }

    private static AegisReleaseInfrastructureItem Item(AegisReleaseChannelKind channel, string capability, string implementation, bool required)
    {
        return new AegisReleaseInfrastructureItem($"release.{channel}.{capability}".Replace(" ", "-", StringComparison.OrdinalIgnoreCase).ToLowerInvariant(), channel, capability, implementation, required);
    }
}
