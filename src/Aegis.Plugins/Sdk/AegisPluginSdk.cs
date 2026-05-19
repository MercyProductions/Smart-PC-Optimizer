using Aegis.Shared.Ecosystem;

namespace Aegis.Plugins.Sdk;

public interface IAegisPluginContext
{
    string PluginId { get; }
    IReadOnlyDictionary<string, string> Permissions { get; }
    Task PublishEventAsync(AegisEventEnvelope envelope, CancellationToken cancellationToken = default);
}

public interface IAegisDiagnosticPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<IReadOnlyList<AegisDiagnosticWorkflow>> AnalyzeAsync(AegisSystemSnapshot snapshot, AegisKnowledgeGraph graph, IAegisPluginContext context, CancellationToken cancellationToken = default);
}

public interface IAegisMonitoringPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<IReadOnlyList<AegisEventEnvelope>> ObserveAsync(IReadOnlyList<AegisTelemetryRecord> telemetry, IAegisPluginContext context, CancellationToken cancellationToken = default);
}

public interface IAegisCleanupPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<IReadOnlyList<AegisStorageIntelligenceFinding>> PreviewAsync(IAegisPluginContext context, CancellationToken cancellationToken = default);
}

public interface IAegisRepairPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<AegisLayeredRepairFlow> BuildRepairFlowAsync(AegisReliabilityPattern pattern, IAegisPluginContext context, CancellationToken cancellationToken = default);
}

public interface IAegisVisualizationPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<IReadOnlyList<AegisVisualizationArtifact>> BuildVisualizationsAsync(AegisKnowledgeGraph graph, AegisSystemStateSnapshot state, IAegisPluginContext context, CancellationToken cancellationToken = default);
}

public interface IAegisReportingPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<AegisReportArtifact> GenerateAsync(AegisReportRequest request, IAegisPluginContext context, CancellationToken cancellationToken = default);
}

public interface IAegisDeviceModelPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<IReadOnlyList<AegisDeviceInsight>> AnalyzeDeviceAsync(AegisUnifiedDeviceModel model, IAegisPluginContext context, CancellationToken cancellationToken = default);
}

public interface IAegisStabilityPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<IReadOnlyList<AegisFailureCluster>> AnalyzeStabilityAsync(AegisStabilityAnalytics analytics, IAegisPluginContext context, CancellationToken cancellationToken = default);
}

public interface IAegisHardwareIntegrationPlugin
{
    AegisPluginManifest Manifest { get; }
    Task<IReadOnlyList<AegisHardwareDiagnosticFinding>> InspectHardwareAsync(IReadOnlyList<AegisEnvironmentSignal> environment, IAegisPluginContext context, CancellationToken cancellationToken = default);
}
