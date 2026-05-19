using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Technician;

public sealed class DeveloperTechnicianModeService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public DeveloperTechnicianModeService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string PanelsFile => Path.Combine(_paths.Technician, "developer-technician-panels.json");

    public async Task<IReadOnlyList<AegisTechnicianPanel>> LoadPanelsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var panels = new List<AegisTechnicianPanel>
        {
            Panel(AegisTechnicianPanelKind.EventViewer, "Raw Event Viewer Access", "Read-only event context for crashes, hangs, update failures, and service instability.", ["Application", "System", "Windows Reliability"], "Read-only log queries; no event log clearing.", false),
            Panel(AegisTechnicianPanelKind.EtwTrace, "ETW Trace Workspace", "Placeholder for bounded ETW sessions useful for disk, CPU, boot, and networking diagnostics.", ["ETW providers", "Performance counters"], "Trace capture must be explicit, time-bounded, and local.", true),
            Panel(AegisTechnicianPanelKind.ServiceDependencyMap, "Service Dependency Map", "Maps service ownership, dependencies, failure signals, and repair workflow suggestions.", ["Service Control Manager", "Aegis Knowledge Graph"], "Do not disable Microsoft services automatically.", false),
            Panel(AegisTechnicianPanelKind.DriverInventory, "Driver Inventory", "Technician view of driver providers, versions, crash-prone hints, and runtime dependencies.", ["PnP signed drivers", "Runtime mapping"], "Guidance only; Aegis does not auto-download drivers.", false),
            Panel(AegisTechnicianPanelKind.RuntimeDiagnostics, "Runtime Diagnostics", "Checks .NET, Visual C++, DirectX, Vulkan, OpenGL, GPU APIs, and missing-dependency signals.", ["Runtime mapper", "System inventory"], "Official installer guidance only; no bundled third-party installers.", false),
            Panel(AegisTechnicianPanelKind.AdvancedLogging, "Advanced Logging", "Structured platform logs, event-bus envelopes, repair logs, automation logs, and diagnostic bundle review.", ["SQLite logs", "JSON snapshots", "Rotating logs"], "Local-only logs with review before export.", false)
        };

        await _store.WriteAsync(PanelsFile, panels, cancellationToken);
        return panels;
    }

    private static AegisTechnicianPanel Panel(AegisTechnicianPanelKind kind, string title, string description, IReadOnlyList<string> sources, string boundary, bool requiresElevation)
    {
        return new AegisTechnicianPanel($"technician.{kind.ToString().ToLowerInvariant()}", kind, title, description, sources, boundary, requiresElevation);
    }
}
