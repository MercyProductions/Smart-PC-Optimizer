using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Security;

public sealed class SecureArchitectureBoundaryService
{
    public IReadOnlyList<AegisSecureBoundary> LoadBoundaries()
    {
        return
        [
            Boundary("boundary.ui", AegisSecureBoundaryKind.Ui, "Aegis.Launcher", "Read models, request actions, display status.", "UI cannot directly perform elevated repair or cleanup.", false, false),
            Boundary("boundary.service", AegisSecureBoundaryKind.BackgroundService, "AegisSmartOptimizer.Service", "Scheduled scans, monitoring, local telemetry, diagnostics.", "Service actions are routed through IPC and policy validation.", false, false),
            Boundary("boundary.elevated", AegisSecureBoundaryKind.ElevatedAction, "Repair Host", "Admin-only repair actions after confirmation.", "Every elevated action requires validation, logging, and rollback plan.", true, true),
            Boundary("boundary.plugins", AegisSecureBoundaryKind.Plugin, "Aegis.Plugins", "Manifest-approved plugin surfaces only.", "Plugins declare permissions and run isolated where required.", false, true),
            Boundary("boundary.repair", AegisSecureBoundaryKind.RepairOperation, "Aegis.Core.Reliability", "Layered repair flows with validate/simulate/verify/rollback.", "No random repair command can bypass workflow stages.", true, true),
            Boundary("boundary.ipc", AegisSecureBoundaryKind.Ipc, "Aegis.Core.Runtime", "Structured local runtime messages.", "Message payloads are typed contracts, not shell command strings.", false, false),
            Boundary("boundary.validation", AegisSecureBoundaryKind.ValidationLayer, "Aegis.Core.Security", "Permission, risk, source, and rollback validation.", "State-changing actions must pass validation before execution.", false, false),
            Boundary("boundary.sandbox", AegisSecureBoundaryKind.Sandbox, "Future Plugin Host", "Sandboxed execution where possible.", "Untrusted plugin execution is blocked until sandbox support exists.", false, true)
        ];
    }

    private static AegisSecureBoundary Boundary(
        string id,
        AegisSecureBoundaryKind kind,
        string owner,
        string operations,
        string validation,
        bool elevation,
        bool isolated)
    {
        return new AegisSecureBoundary(id, kind, owner, operations, validation, elevation, isolated);
    }
}
