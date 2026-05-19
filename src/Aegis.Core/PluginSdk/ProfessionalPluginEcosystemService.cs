using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.PluginSdk;

public sealed class ProfessionalPluginEcosystemService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public ProfessionalPluginEcosystemService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string CapabilitiesFile => Path.Combine(_paths.PluginSdk, "professional-plugin-capabilities.json");

    public async Task<IReadOnlyList<AegisProfessionalPluginCapability>> BuildAsync(
        IEnumerable<AegisPluginSdkContract> contracts,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var contractList = contracts.ToList();
        var capabilities = new List<AegisProfessionalPluginCapability>
        {
            Capability(AegisProfessionalPluginKind.Monitoring, "Monitoring Modules", "IAegisMonitoringPlugin", contractList, ["publish.events", "read.telemetry"], true, "Must publish bounded, local-only observations."),
            Capability(AegisProfessionalPluginKind.Diagnostic, "Diagnostic Modules", "IAegisDiagnosticPlugin", contractList, ["read.telemetry", "read.events"], true, "Must return evidence-first workflows without side effects."),
            Capability(AegisProfessionalPluginKind.Repair, "Repair Modules", "IAegisRepairPlugin", contractList, ["requires-confirmation", "rollback-required"], true, "Must provide preview, confirmation, verification, and rollback metadata."),
            Capability(AegisProfessionalPluginKind.Visualization, "Visualization Modules", "IAegisVisualizationPlugin", contractList, ["read-only"], false, "Must not mutate system or platform state."),
            Capability(AegisProfessionalPluginKind.HardwareIntegration, "Hardware Integrations", "IAegisHardwareIntegrationPlugin", contractList, ["hardware-read", "publish.events"], true, "Must be read-only and vendor-neutral unless explicitly trusted.")
        };

        await _store.WriteAsync(CapabilitiesFile, capabilities, cancellationToken);
        return capabilities;
    }

    private static AegisProfessionalPluginCapability Capability(
        AegisProfessionalPluginKind kind,
        string name,
        string contract,
        IEnumerable<AegisPluginSdkContract> contracts,
        IReadOnlyList<string> permissions,
        bool isolated,
        string validation)
    {
        var knownContract = contracts.Any(item => contract.Contains(item.ApiName, StringComparison.OrdinalIgnoreCase));
        return new AegisProfessionalPluginCapability(
            $"professional-plugin.{kind.ToString().ToLowerInvariant()}",
            kind,
            name,
            knownContract ? contract : $"{contract} (planned extension)",
            permissions,
            isolated,
            validation);
    }
}
