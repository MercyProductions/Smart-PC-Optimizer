using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.PluginSdk;

public sealed class PluginSdkRegistryService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PluginSdkRegistryService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string ContractsFile => Path.Combine(_paths.PluginSdk, "plugin-sdk-contracts.json");

    public async Task<IReadOnlyList<AegisPluginSdkContract>> LoadContractsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var contracts = await _store.ReadAsync<List<AegisPluginSdkContract>>(ContractsFile, cancellationToken);
        if (contracts is { Count: > 0 })
        {
            return contracts;
        }

        contracts =
        [
            Contract("sdk.diagnostics", AegisPluginSdkSurface.Diagnostics, "IAegisDiagnosticPlugin", ["AegisSystemSnapshot", "AegisKnowledgeGraph"], ["AegisDiagnosticWorkflow", "AegisHealthSignal"], ["read.telemetry", "read.events"], true),
            Contract("sdk.monitoring", AegisPluginSdkSurface.Monitoring, "IAegisMonitoringPlugin", ["AegisTelemetryRecord"], ["AegisEventEnvelope", "AegisRealtimeEvent"], ["publish.events"], true),
            Contract("sdk.cleanup", AegisPluginSdkSurface.Cleanup, "IAegisCleanupPlugin", ["CleanupPreviewRequest"], ["CleanupPreviewResult"], ["known-safe-cache-only"], true),
            Contract("sdk.repair", AegisPluginSdkSurface.Repair, "IAegisRepairPlugin", ["AegisLayeredRepairFlow"], ["RepairPreview", "RepairVerification"], ["requires-confirmation", "rollback-required"], true),
            Contract("sdk.visualization", AegisPluginSdkSurface.Visualization, "IAegisVisualizationPlugin", ["AegisKnowledgeGraph", "AegisSystemStateSnapshot"], ["AegisVisualizationArtifact"], ["read-only"], false),
            Contract("sdk.reporting", AegisPluginSdkSurface.Reporting, "IAegisReportingPlugin", ["AegisReportRequest"], ["AegisReportArtifact"], ["write.reports"], false),
            Contract("sdk.device-model", AegisPluginSdkSurface.DeviceModel, "IAegisDeviceModelPlugin", ["AegisUnifiedDeviceModel"], ["AegisDeviceInsight", "AegisDeviceComponent"], ["read.device-model"], true),
            Contract("sdk.stability", AegisPluginSdkSurface.Stability, "IAegisStabilityPlugin", ["AegisStabilityAnalytics"], ["AegisFailureCluster", "AegisRepairIntelligenceItem"], ["read.events", "read.stability"], true),
            Contract("sdk.hardware-integration", AegisPluginSdkSurface.HardwareIntegration, "IAegisHardwareIntegrationPlugin", ["AegisEnvironmentSignal", "AegisDeviceComponent"], ["AegisHardwareDiagnosticFinding", "AegisEventEnvelope"], ["hardware-read", "publish.events"], true)
        ];

        await _store.WriteAsync(ContractsFile, contracts, cancellationToken);
        return contracts;
    }

    private static AegisPluginSdkContract Contract(
        string id,
        AegisPluginSdkSurface surface,
        string api,
        IReadOnlyList<string> inputs,
        IReadOnlyList<string> outputs,
        IReadOnlyList<string> permissions,
        bool isolated)
    {
        return new AegisPluginSdkContract(id, surface, api, "0.12.0", inputs, outputs, permissions, isolated);
    }
}
