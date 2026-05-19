using Aegis.Core.Launcher;
using Aegis.Shared.Ecosystem;

namespace Aegis.Services.Modules;

public sealed class ModuleServiceCoordinator
{
    private readonly AegisModuleRegistry _registry;

    public ModuleServiceCoordinator(AegisModuleRegistry registry)
    {
        _registry = registry;
    }

    public async Task<IReadOnlyList<AegisModuleRuntimeState>> SyncLocalStatesAsync(CancellationToken cancellationToken = default)
    {
        var modules = await _registry.LoadModulesAsync(cancellationToken);
        var states = await _registry.LoadStatesAsync(cancellationToken);
        foreach (var module in modules.Where(m => m.SupportsService))
        {
            var existing = states.FirstOrDefault(s => s.ModuleId == module.Id);
            await _registry.SyncStateAsync(new AegisModuleRuntimeState(
                module.Id,
                existing?.State ?? AegisModuleState.Installed,
                DateTimeOffset.Now,
                module.Version,
                module.SupportsService ? "Service-capable module." : "UI-only module.",
                existing?.HealthScore ?? 90),
                cancellationToken);
        }

        return await _registry.LoadStatesAsync(cancellationToken);
    }
}
