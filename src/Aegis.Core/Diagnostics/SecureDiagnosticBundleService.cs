using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Diagnostics;

public sealed class SecureDiagnosticBundleService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public SecureDiagnosticBundleService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string BundleHistoryFile => Path.Combine(_paths.DiagnosticBundles, "bundle-history.json");

    public async Task<AegisDiagnosticBundleManifest> CreatePreviewBundleAsync(
        AegisDiagnosticBundleKind kind,
        AegisSystemStateSnapshot snapshot,
        IEnumerable<AegisReliabilityPattern> patterns,
        IEnumerable<AegisRealtimeEvent> events,
        IEnumerable<AegisStorageIntelligenceFinding> storageFindings,
        IEnumerable<AegisRuntimeEnvironmentItem> runtimeItems,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var id = $"bundle.{DateTimeOffset.Now:yyyyMMddHHmmss}";
        var bundleDirectory = Path.Combine(_paths.DiagnosticBundles, id);
        Directory.CreateDirectory(bundleDirectory);

        var artifacts = new List<string>();
        artifacts.Add(await WriteArtifactAsync(bundleDirectory, "system-state.json", snapshot, cancellationToken));
        artifacts.Add(await WriteArtifactAsync(bundleDirectory, "reliability-patterns.json", patterns.ToList(), cancellationToken));
        artifacts.Add(await WriteArtifactAsync(bundleDirectory, "event-summary.json", events.Take(50).ToList(), cancellationToken));
        artifacts.Add(await WriteArtifactAsync(bundleDirectory, "storage-intelligence.json", storageFindings.ToList(), cancellationToken));
        artifacts.Add(await WriteArtifactAsync(bundleDirectory, "runtime-map.json", runtimeItems.ToList(), cancellationToken));
        artifacts.Add(await WriteArtifactAsync(bundleDirectory, "privacy-note.txt", "Diagnostic bundles are local exports. Review before sharing. They may include machine names, paths, event summaries, and hardware/runtime metadata.", cancellationToken));

        var manifest = new AegisDiagnosticBundleManifest(
            id,
            DateTimeOffset.Now,
            kind,
            $"{kind} Diagnostic Bundle",
            bundleDirectory,
            artifacts.Select(Path.GetFileName).Where(name => !string.IsNullOrWhiteSpace(name)).Cast<string>().ToList(),
            true,
            true,
            "Bundle generated locally for support workflows. It is not uploaded or transmitted by Aegis.");

        artifacts.Add(await WriteArtifactAsync(bundleDirectory, "manifest.json", manifest, cancellationToken));
        await SaveManifestAsync(manifest, cancellationToken);
        return manifest with { IncludedArtifacts = artifacts.Select(Path.GetFileName).Where(name => !string.IsNullOrWhiteSpace(name)).Cast<string>().ToList() };
    }

    public async Task<IReadOnlyList<AegisDiagnosticBundleManifest>> LoadHistoryAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<List<AegisDiagnosticBundleManifest>>(BundleHistoryFile, cancellationToken) ?? [];
    }

    private async Task SaveManifestAsync(AegisDiagnosticBundleManifest manifest, CancellationToken cancellationToken)
    {
        var manifests = (await LoadHistoryAsync(cancellationToken)).ToList();
        manifests.Insert(0, manifest);
        await _store.WriteAsync(BundleHistoryFile, manifests.Take(100).ToList(), cancellationToken);
    }

    private async Task<string> WriteArtifactAsync<T>(string bundleDirectory, string fileName, T value, CancellationToken cancellationToken)
    {
        var path = Path.Combine(bundleDirectory, fileName);
        await _store.WriteAsync(path, value, cancellationToken);
        return path;
    }
}
