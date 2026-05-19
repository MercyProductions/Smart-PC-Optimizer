using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Technician;

public sealed class AdvancedTechnicianToolingService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AdvancedTechnicianToolingService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string ArtifactsFile => Path.Combine(_paths.Technician, "technician-artifacts.json");

    public async Task<IReadOnlyList<AegisTechnicianArtifact>> BuildCatalogAsync(
        IEnumerable<AegisAdvancedRootCauseCase> rootCauseCases,
        IEnumerable<AegisDeviceAgingSignal> agingSignals,
        IEnumerable<AegisSmartPriorityItem> priorities,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var artifacts = new List<AegisTechnicianArtifact>
        {
            Artifact(AegisTechnicianArtifactKind.DiagnosticBundle, "Diagnostic bundle", "diagnostic-bundles", "Logs, scan reports, device snapshots, and stability summaries.", "Export only; user chooses sharing.", true),
            Artifact(AegisTechnicianArtifactKind.TimelineExport, "Timeline export", "timeline", "Health score, workload, and reliability events over time.", "Local report export.", false),
            Artifact(AegisTechnicianArtifactKind.PerformanceCapture, "Performance capture", "performance-capture", "Low-overhead CPU, RAM, disk, and workload samples.", "Bounded capture duration.", false),
            Artifact(AegisTechnicianArtifactKind.ServiceDependencyGraph, "Service dependency graph", "service-graph", "Service ownership and dependency relationships for repair planning.", "Read-only graph.", false),
            Artifact(AegisTechnicianArtifactKind.HardwareSnapshot, "Hardware snapshot", "hardware-snapshot", "Storage, runtime, driver, thermal, and battery state.", "Local snapshot with privacy review.", true)
        };

        if (rootCauseCases.Any(item => item.RequiresConfirmation) || priorities.Any(item => item.RequiresConfirmation))
        {
            artifacts.Add(Artifact(AegisTechnicianArtifactKind.RepairScript, "Repair script preview", "repair-script-preview", "Step-by-step repair commands prepared as review-only text.", "Never executed automatically.", true));
        }

        if (agingSignals.Any(item => item.RiskScore >= 75))
        {
            artifacts.Add(Artifact(AegisTechnicianArtifactKind.DiagnosticBundle, "Aging risk package", "aging-risk", "Long-term storage, thermal, startup, battery, memory, and driver aging signals.", "Local export with user-controlled sharing.", true));
        }

        await _store.WriteAsync(ArtifactsFile, artifacts, cancellationToken);
        return artifacts;
    }

    private AegisTechnicianArtifact Artifact(
        AegisTechnicianArtifactKind kind,
        string name,
        string folder,
        string contents,
        string boundary,
        bool personalData)
    {
        var localPath = Path.Combine(_paths.Technician, folder);
        return new AegisTechnicianArtifact(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, name, localPath, contents, boundary, personalData);
    }
}
