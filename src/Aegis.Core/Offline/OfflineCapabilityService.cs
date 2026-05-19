using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Offline;

public sealed class OfflineCapabilityService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public OfflineCapabilityService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string OfflineFile => Path.Combine(_paths.Runtime, "offline-capabilities.json");

    public async Task<IReadOnlyList<AegisOfflineCapabilityStatus>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var capabilities = new List<AegisOfflineCapabilityStatus>
        {
            Capability(AegisOfflineCapabilityKind.LocalAi, "Local recommendation explanations", "Rule-based local assistants and optional local model hooks.", true, "None required", "Recommendations can be generated without network access."),
            Capability(AegisOfflineCapabilityKind.LocalDiagnostics, "Local diagnostics", "WMI, performance counters, Event Viewer, snapshots, and local reports.", true, "None required", "Diagnostics avoid cloud APIs."),
            Capability(AegisOfflineCapabilityKind.LocalStorage, "Local storage", "SQLite, JSON snapshots, rotating logs, and local bundles.", true, "None required", "Data remains under the Aegis local platform directory."),
            Capability(AegisOfflineCapabilityKind.OfflineReports, "Offline reports", "TXT, JSON, PDF-ready report artifacts and technician exports.", true, "None required", "Reports are generated locally before optional sharing."),
            Capability(AegisOfflineCapabilityKind.NoCloudRequired, "No cloud dependency", "Cloud sync is optional and disabled unless a future user-facing account flow enables it.", true, "Optional only", "The launcher remains functional offline.")
        };

        await _store.WriteAsync(OfflineFile, capabilities, cancellationToken);
        return capabilities;
    }

    private static AegisOfflineCapabilityStatus Capability(
        AegisOfflineCapabilityKind kind,
        string capability,
        string implementation,
        bool offline,
        string cloud,
        string validation)
    {
        return new AegisOfflineCapabilityStatus($"offline.{kind.ToString().ToLowerInvariant()}", kind, capability, implementation, offline, cloud, validation);
    }
}
