using System.Text.Json;
using AegisSmartOptimizer.Core.Contracts;

namespace AegisSmartOptimizer.Core.Integration;

public sealed class AegisIntegrationHub
{
    private readonly string _rootPath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public AegisIntegrationHub(string rootPath)
    {
        _rootPath = rootPath;
    }

    public IReadOnlyList<IntegrationEndpoint> GetEndpoints()
    {
        return
        [
            new IntegrationEndpoint("Aegis Automatic Troubleshooter", Path.Combine(_rootPath, "Aegis Automatic Troubleshooter"), true, "Launch blockers, runtimes, security conflicts, and repair handoff."),
            new IntegrationEndpoint("Aegis Network Tools", Path.Combine(_rootPath, "Aegis Network Tools"), true, "Adapter, DNS, latency, and Winsock diagnostics handoff."),
            new IntegrationEndpoint("Aegis Monitoring Tools", Path.Combine(_rootPath, "Aegis Monitoring Tools"), true, "Telemetry history and system health handoff."),
            new IntegrationEndpoint("Future Aegis Utilities", Path.Combine(_rootPath, "Shared"), true, "Shared system readiness and plugin descriptors.")
        ];
    }

    public async Task<string> ExportSnapshotAsync(OperationsSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_rootPath);
        var path = Path.Combine(_rootPath, "operations-snapshot.json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, snapshot, _jsonOptions, cancellationToken);
        return path;
    }
}
