using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Security;

public sealed class PlatformSecurityBoundaryService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PlatformSecurityBoundaryService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string ControlsFile => Path.Combine(_paths.Architecture, "security-controls.json");

    public async Task<IReadOnlyList<AegisSecurityControl>> LoadControlsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var controls = new List<AegisSecurityControl>
        {
            Control(AegisSecurityControlKind.ElevatedOperationBoundary, "Repair/Elevated worker", "Elevation must be explicit, scoped, and logged.", false, true, "Reject operation and show permission guidance."),
            Control(AegisSecurityControlKind.MonitoringBoundary, "Monitoring service", "Read-only telemetry collection with adaptive polling budgets.", false, false, "Throttle or stop sampling."),
            Control(AegisSecurityControlKind.PluginExecutionBoundary, "Plugin host", "Plugin manifest permissions must match SDK contracts.", true, false, "Disable plugin and quarantine manifest."),
            Control(AegisSecurityControlKind.UserInterfaceBoundary, "WPF UI", "UI may request commands but not mutate system state directly.", false, false, "Route through IPC contract validation."),
            Control(AegisSecurityControlKind.PermissionValidation, "Internal API", "Every command includes source layer, target layer, and contract id.", false, false, "Reject malformed message."),
            Control(AegisSecurityControlKind.SignedPluginSupport, "Plugin marketplace", "Signed plugin metadata is required for trusted distribution channel.", true, false, "Mark plugin untrusted and require explicit local trust."),
            Control(AegisSecurityControlKind.IntegrityCheck, "Release payload", "Hash binaries, manifests, and migration files before release activation.", true, false, "Block activation and retain previous version."),
            Control(AegisSecurityControlKind.SandboxExecution, "Future plugin sandbox", "Isolation metadata is mandatory for diagnostics, monitoring, repair, and hardware integrations.", true, false, "Run read-only or refuse execution.")
        };

        await _store.WriteAsync(ControlsFile, controls, cancellationToken);
        return controls;
    }

    private static AegisSecurityControl Control(AegisSecurityControlKind kind, string boundary, string validation, bool signature, bool elevation, string failure)
    {
        return new AegisSecurityControl($"security.{kind.ToString().ToLowerInvariant()}", kind, boundary, validation, signature, elevation, failure);
    }
}
