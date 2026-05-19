using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Plugins.Marketplace;

public interface IAegisPlugin
{
    AegisPluginManifest Manifest { get; }
}

public sealed class PluginMarketplace
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PluginMarketplace(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string CatalogFile => Path.Combine(_paths.Marketplace, "catalog.json");

    public async Task<IReadOnlyList<AegisMarketplaceEntry>> LoadCatalogAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var catalog = await _store.ReadAsync<List<AegisMarketplaceEntry>>(CatalogFile, cancellationToken);
        var defaults = DefaultCatalog();
        if (catalog is { Count: > 0 })
        {
            var merged = defaults
                .Concat(catalog.Where(entry => defaults.All(defaultEntry => !defaultEntry.Manifest.Id.Equals(entry.Manifest.Id, StringComparison.OrdinalIgnoreCase))))
                .ToList();

            await _store.WriteAsync(CatalogFile, merged, cancellationToken);
            return merged;
        }

        await _store.WriteAsync(CatalogFile, defaults, cancellationToken);
        return defaults;
    }

    public IReadOnlyList<string> Validate(AegisPluginManifest manifest)
    {
        var issues = new List<string>();
        if (string.IsNullOrWhiteSpace(manifest.Id)) issues.Add("Plugin id is required.");
        if (string.IsNullOrWhiteSpace(manifest.Name)) issues.Add("Plugin name is required.");
        if (manifest.RequiresElevation && !manifest.RunsIsolated) issues.Add("Elevated plugins must run isolated.");
        if (manifest.Permissions.Any(p => p.Contains("documents", StringComparison.OrdinalIgnoreCase))) issues.Add("Plugins may not request broad user document access.");
        return issues;
    }

    private static AegisMarketplaceEntry Entry(string id, string name, AegisPluginKind kind, string description, bool trusted)
    {
        return new AegisMarketplaceEntry(
            new AegisPluginManifest(id, name, kind, "0.12.0", "Aegis", $"{id}.plugin.json", false, true, ["local-data"]),
            description,
            string.Empty,
            false,
            trusted);
    }

    private static List<AegisMarketplaceEntry> DefaultCatalog()
    {
        return
        [
            Entry("market.monitoring.basic", "Local Monitoring Pack", AegisPluginKind.Monitoring, "Adds additional local-only telemetry views.", true),
            Entry("market.cleanup.safe-cache", "Safe Cache Cleanup Pack", AegisPluginKind.Cleanup, "Adds new known-safe cleanup detectors after review.", false),
            Entry("market.repair.network", "Network Repair Pack", AegisPluginKind.Repair, "Adds guided DNS, Winsock, and adapter workflows.", false),
            Entry("market.hardware.deep", "Hardware Diagnostics Pack", AegisPluginKind.HardwareDiagnostics, "Adds vendor-neutral battery, SMART, fan, thermal, and memory diagnostics.", true),
            Entry("market.theme.aegis-silver", "Aegis Silver Theme", AegisPluginKind.Theme, "Adds a silver-accent enterprise theme.", true),
            Entry("market.automation.weekly-care", "Weekly Care Automation Pack", AegisPluginKind.AutomationPack, "Adds scheduled scan and report workflows.", true)
        ];
    }
}
