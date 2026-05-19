using System.IO;
using System.Text.Json;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class PluginRegistryService
{
    private readonly AppDataStore _store;

    public PluginRegistryService(AppDataStore store)
    {
        _store = store;
    }

    public async Task<IReadOnlyList<AegisPluginDescriptor>> LoadAsync()
    {
        var stored = await _store.LoadPluginsAsync();
        var builtIns = BuiltInPlugins();
        var pluginDirectory = Path.Combine(_store.BasePath, "Plugins");
        Directory.CreateDirectory(pluginDirectory);
        var discovered = DiscoverPluginManifests(pluginDirectory);

        var combined = builtIns
            .Concat(stored.Where(p => !p.IsBuiltIn))
            .Concat(discovered)
            .GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(p => p.Type)
            .ThenBy(p => p.Name)
            .ToList();

        await _store.SavePluginsAsync(combined);
        return combined;
    }

    public async Task ToggleAsync(AegisPluginDescriptor plugin)
    {
        var plugins = (await _store.LoadPluginsAsync()).ToList();
        var stored = plugins.FirstOrDefault(p => p.Id.Equals(plugin.Id, StringComparison.OrdinalIgnoreCase));
        if (stored is not null && !stored.IsBuiltIn)
        {
            stored.IsEnabled = !stored.IsEnabled;
            await _store.SavePluginsAsync(plugins);
        }
    }

    private static IEnumerable<AegisPluginDescriptor> DiscoverPluginManifests(string pluginDirectory)
    {
        foreach (var manifest in Directory.EnumerateFiles(pluginDirectory, "plugin.json", SearchOption.AllDirectories))
        {
            AegisPluginDescriptor? plugin = null;
            try
            {
                plugin = JsonSerializer.Deserialize<AegisPluginDescriptor>(File.ReadAllText(manifest), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch
            {
                // Bad plugin manifests are ignored until the author fixes them.
            }

            if (plugin is not null)
            {
                yield return new AegisPluginDescriptor
                {
                    Id = plugin.Id,
                    Name = plugin.Name,
                    Type = plugin.Type,
                    Version = plugin.Version,
                    Description = plugin.Description,
                    EntryPoint = string.IsNullOrWhiteSpace(plugin.EntryPoint) ? manifest : plugin.EntryPoint,
                    IsEnabled = plugin.IsEnabled,
                    IsBuiltIn = plugin.IsBuiltIn
                };
            }
        }
    }

    private static List<AegisPluginDescriptor> BuiltInPlugins()
    {
        return
        [
            new AegisPluginDescriptor { Id = "builtin.monitoring", Name = "Core Real-Time Monitor", Type = "Monitoring", Version = "0.12.0", Description = "CPU, RAM, disk, network, thermal, workload awareness, device aging, reliability, event-bus, device-model, and performance-budget telemetry.", IsBuiltIn = true },
            new AegisPluginDescriptor { Id = "builtin.diagnostics", Name = "Windows Diagnostics Pack", Type = "Diagnostic", Version = "0.12.0", Description = "Defender, Firewall, Update, Event Viewer, CBS, runtime, advanced root-cause analysis, correlation, stability analytics, and architecture validation.", IsBuiltIn = true },
            new AegisPluginDescriptor { Id = "builtin.optimizer", Name = "Safe Optimizer Pack", Type = "Optimizer", Version = "0.12.0", Description = "Dry-run-first cleanup, startup review, gaming mode, command-center coordination, passive intelligence, autonomous maintenance, behavior modeling, and dynamic optimization.", IsBuiltIn = true },
            new AegisPluginDescriptor { Id = "builtin.repair", Name = "Safe Repair Shortcuts", Type = "Repair", Version = "0.12.0", Description = "DNS, Winsock, SFC, DISM, update cache, icon cache, Explorer repair, repair validation, rollback planning, technician artifacts, and automation studio safety gates.", IsBuiltIn = true }
        ];
    }
}
