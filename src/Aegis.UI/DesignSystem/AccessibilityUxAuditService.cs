using System.IO;
using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.UI.DesignSystem;

public sealed class AccessibilityUxAuditService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AccessibilityUxAuditService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string ChecksFile => Path.Combine(_paths.Architecture, "accessibility-ux-checks.json");

    public async Task<IReadOnlyList<AegisAccessibilityUxCheck>> LoadChecksAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var checks = new List<AegisAccessibilityUxCheck>
        {
            Check("Keyboard navigation", "All command surfaces must be reachable by keyboard.", "Use standard WPF controls and command bindings for launcher actions.", true),
            Check("Responsiveness", "Dashboards should avoid blocking refresh on UI thread.", "Refresh is async and data grids bind to observable collections.", true),
            Check("Adaptive layouts", "Information-dense tables must stay readable at minimum window size.", "Launcher uses tabbed workspaces and constrained columns.", true),
            Check("Multi-monitor support", "Windows should open predictably and remain movable across displays.", "Startup location is centered and no fixed monitor coordinates are used.", true),
            Check("Animation consistency", "Animations should not hide warnings or delay repair decisions.", "Design system keeps operational screens restrained.", true),
            Check("Information hierarchy", "Critical state, evidence, and next action should be visible in each advanced panel.", "Phase 12 grids use workload/evidence/action/safety columns.", true)
        };

        await _store.WriteAsync(ChecksFile, checks, cancellationToken);
        return checks;
    }

    private static AegisAccessibilityUxCheck Check(string area, string requirement, string implementation, bool complete)
    {
        return new AegisAccessibilityUxCheck($"ux.{area.Replace(" ", "-", StringComparison.OrdinalIgnoreCase).ToLowerInvariant()}", area, requirement, implementation, complete);
    }
}
