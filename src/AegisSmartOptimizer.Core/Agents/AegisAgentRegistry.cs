namespace AegisSmartOptimizer.Core.Agents;

public sealed class AegisAgentRegistry
{
    private readonly List<IAegisAgent> _agents = [];

    public AegisAgentRegistry(IEnumerable<IAegisAgent> agents)
    {
        _agents.AddRange(agents);
    }

    public IReadOnlyList<IAegisAgent> Agents => _agents;

    public static AegisAgentRegistry CreateDefault()
    {
        return new AegisAgentRegistry(
        [
            new StorageAgent(),
            new StartupAgent(),
            new RepairAgent(),
            new ServiceHealthAgent(),
            new GamingAgent(),
            new DriverAgent(),
            new NetworkAgent()
        ]);
    }
}
