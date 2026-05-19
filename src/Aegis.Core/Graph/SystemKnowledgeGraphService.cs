using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Graph;

public sealed class SystemKnowledgeGraphService
{
    public AegisKnowledgeGraph Build(IEnumerable<AegisTelemetryRecord> telemetry, IEnumerable<AegisRootCauseChain> chains)
    {
        var chainList = chains.ToList();
        var latest = telemetry
            .GroupBy(record => record.Metric, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(record => record.CreatedAt).First().Value, StringComparer.OrdinalIgnoreCase);

        var nodes = new Dictionary<string, AegisGraphNode>(StringComparer.OrdinalIgnoreCase);
        var edges = new List<AegisGraphEdge>();

        AddCoreNodes(nodes, latest);
        AddCoreEdges(edges);

        foreach (var chain in chainList)
        {
            var chainNodeId = $"node.chain.{chain.Id}";
            AddNode(nodes, new AegisGraphNode(
                chainNodeId,
                chain.Title,
                AegisGraphNodeKind.EventLogError,
                chain.Confidence,
                chain.ImpactScore,
                new Dictionary<string, string>
                {
                    ["rootCause"] = chain.RootCause,
                    ["evidence"] = chain.Evidence
                }));

            foreach (var relatedNodeId in chain.RelatedNodeIds)
            {
                AddNode(nodes, PlaceholderFor(relatedNodeId));
                edges.Add(new AegisGraphEdge(
                    $"edge.{chain.Id}.{relatedNodeId}",
                    relatedNodeId,
                    chainNodeId,
                    AegisGraphEdgeKind.CorrelatesWith,
                    chain.Evidence,
                    chain.Confidence == "High" ? 88 : 72));
            }
        }

        var insights = BuildInsights(nodes.Values, edges, chainList);
        return new AegisKnowledgeGraph(DateTimeOffset.Now, nodes.Values.OrderBy(node => node.Kind).ThenBy(node => node.Label).ToList(), edges, insights);
    }

    private static void AddCoreNodes(IDictionary<string, AegisGraphNode> nodes, IReadOnlyDictionary<string, double> latest)
    {
        AddNode(nodes, new AegisGraphNode("node.hardware.system", "Windows device", AegisGraphNodeKind.HardwareDevice, "Observed", Risk(latest, "DriverWarningCount", 1), Metrics("role", "root device")));
        AddNode(nodes, new AegisGraphNode("node.hardware.gpu", "GPU", AegisGraphNodeKind.HardwareDevice, StatusFor(latest, "GpuTemperatureCelsius", 85, "Thermal pressure", "Normal"), Risk(latest, "GpuTemperatureCelsius", 85), Metrics("temperatureC", Value(latest, "GpuTemperatureCelsius").ToString("0.#"))));
        AddNode(nodes, new AegisGraphNode("node.disk.system", "System disk", AegisGraphNodeKind.HardwareDevice, StatusFor(latest, "DiskUsagePercent", 80, "Busy", "Normal"), Risk(latest, "DiskUsagePercent", 80), Metrics("usagePercent", Value(latest, "DiskUsagePercent").ToString("0.#"))));
        AddNode(nodes, new AegisGraphNode("node.memory.system", "System memory", AegisGraphNodeKind.SystemArea, StatusFor(latest, "RamUsagePercent", 78, "Pressure", "Normal"), Risk(latest, "RamUsagePercent", 78), Metrics("usagePercent", Value(latest, "RamUsagePercent").ToString("0.#"))));
        AddNode(nodes, new AegisGraphNode("node.process.browser", "Browser workload", AegisGraphNodeKind.Process, "Observed", Risk(latest, "BrowserProcessCount", 6), Metrics("processes", Value(latest, "BrowserProcessCount").ToString("0"))));
        AddNode(nodes, new AegisGraphNode("node.process.background", "Background apps", AegisGraphNodeKind.Process, "Observed", Risk(latest, "BackgroundProcessCount", 65), Metrics("processes", Value(latest, "BackgroundProcessCount").ToString("0"))));
        AddNode(nodes, new AegisGraphNode("node.startup.apps", "Startup entries", AegisGraphNodeKind.StartupEntry, "Observed", Risk(latest, "StartupAppCount", 16), Metrics("count", Value(latest, "StartupAppCount").ToString("0"))));
        AddNode(nodes, new AegisGraphNode("node.task.logon", "Logon scheduled tasks", AegisGraphNodeKind.ScheduledTask, "Observed", 8, Metrics("trigger", "logon")));
        AddNode(nodes, new AegisGraphNode("node.service.wuauserv", "Windows Update service", AegisGraphNodeKind.Service, "Observed", Risk(latest, "FailedUpdateCount", 1), Metrics("service", "wuauserv")));
        AddNode(nodes, new AegisGraphNode("node.service.bits", "Background Intelligent Transfer Service", AegisGraphNodeKind.Service, "Observed", Risk(latest, "ServiceCorruptionSignals", 1), Metrics("service", "BITS")));
        AddNode(nodes, new AegisGraphNode("node.driver.display", "Display driver", AegisGraphNodeKind.Driver, "Observed", Risk(latest, "DriverWarningCount", 1), Metrics("driverClass", "display")));
        AddNode(nodes, new AegisGraphNode("node.installed.browser", "Installed browser", AegisGraphNodeKind.InstalledSoftware, "Observed", 6, Metrics("category", "browser")));
        AddNode(nodes, new AegisGraphNode("node.installed.game-launchers", "Game launchers and overlays", AegisGraphNodeKind.InstalledSoftware, "Observed", Risk(latest, "OverlayConflictCount", 2), Metrics("overlays", Value(latest, "OverlayConflictCount").ToString("0"))));
        AddNode(nodes, new AegisGraphNode("node.profile.gaming", "Gaming stability profile", AegisGraphNodeKind.SystemArea, "Available", 0, Metrics("mode", "profile")));
        AddNode(nodes, new AegisGraphNode("node.event.windows-update", "Windows Update event history", AegisGraphNodeKind.EventLogError, "Observed", Risk(latest, "FailedUpdateCount", 1), Metrics("failedUpdates", Value(latest, "FailedUpdateCount").ToString("0"))));
        AddNode(nodes, new AegisGraphNode("node.event.game-crash", "Game crash events", AegisGraphNodeKind.EventLogError, "Observed", Risk(latest, "GameCrashCount", 1), Metrics("crashes", Value(latest, "GameCrashCount").ToString("0"))));
        AddNode(nodes, new AegisGraphNode("node.event.bsod", "BSOD indicators", AegisGraphNodeKind.EventLogError, "Observed", Risk(latest, "BsodCount", 1), Metrics("count", Value(latest, "BsodCount").ToString("0"))));
    }

    private static void AddCoreEdges(List<AegisGraphEdge> edges)
    {
        edges.Add(new AegisGraphEdge("edge.browser.memory", "node.process.browser", "node.memory.system", AegisGraphEdgeKind.DependsOn, "Browser process memory contributes to RAM pressure.", 75));
        edges.Add(new AegisGraphEdge("edge.startup.disk", "node.startup.apps", "node.disk.system", AegisGraphEdgeKind.Triggers, "Startup items can drive disk activity during sign-in.", 78));
        edges.Add(new AegisGraphEdge("edge.logon.startup", "node.task.logon", "node.startup.apps", AegisGraphEdgeKind.LaunchedBy, "Logon triggers can create startup load.", 72));
        edges.Add(new AegisGraphEdge("edge.update.bits", "node.service.bits", "node.service.wuauserv", AegisGraphEdgeKind.DependsOn, "Windows Update commonly depends on transfer service health.", 80));
        edges.Add(new AegisGraphEdge("edge.display.gpu", "node.driver.display", "node.hardware.gpu", AegisGraphEdgeKind.RunsOnDevice, "Display driver stability is tied to GPU health.", 76));
        edges.Add(new AegisGraphEdge("edge.game.gpu", "node.event.game-crash", "node.hardware.gpu", AegisGraphEdgeKind.CorrelatesWith, "Game crashes are evaluated with thermal and driver context.", 70));
        edges.Add(new AegisGraphEdge("edge.driver.bsod", "node.driver.display", "node.event.bsod", AegisGraphEdgeKind.WritesEvent, "Driver failures can surface as kernel stability events.", 74));
        edges.Add(new AegisGraphEdge("edge.launchers.gaming", "node.installed.game-launchers", "node.profile.gaming", AegisGraphEdgeKind.CorrelatesWith, "Overlays and launchers affect gaming readiness.", 68));
    }

    private static IReadOnlyList<string> BuildInsights(IEnumerable<AegisGraphNode> nodes, IEnumerable<AegisGraphEdge> edges, IReadOnlyList<AegisRootCauseChain> chains)
    {
        var highRiskNodes = nodes.Count(node => node.RiskScore >= 15);
        return
        [
            $"{chains.Count} root-cause chains mapped into the local knowledge graph.",
            $"{highRiskNodes} graph nodes currently carry elevated risk.",
            $"{edges.Count()} relationships connect processes, services, drivers, tasks, hardware, software, and events."
        ];
    }

    private static void AddNode(IDictionary<string, AegisGraphNode> nodes, AegisGraphNode node)
    {
        if (!nodes.ContainsKey(node.Id))
        {
            nodes[node.Id] = node;
        }
    }

    private static AegisGraphNode PlaceholderFor(string id)
    {
        return new AegisGraphNode(id, LabelFromId(id), KindFromId(id), "Linked", 5, Metrics("source", "correlation"));
    }

    private static string LabelFromId(string id)
    {
        var last = id.Split('.').LastOrDefault() ?? id;
        return string.Join(' ', last.Split('-', StringSplitOptions.RemoveEmptyEntries)).Trim();
    }

    private static AegisGraphNodeKind KindFromId(string id)
    {
        if (id.Contains(".service.", StringComparison.OrdinalIgnoreCase)) return AegisGraphNodeKind.Service;
        if (id.Contains(".driver.", StringComparison.OrdinalIgnoreCase)) return AegisGraphNodeKind.Driver;
        if (id.Contains(".task.", StringComparison.OrdinalIgnoreCase)) return AegisGraphNodeKind.ScheduledTask;
        if (id.Contains(".startup.", StringComparison.OrdinalIgnoreCase)) return AegisGraphNodeKind.StartupEntry;
        if (id.Contains(".hardware.", StringComparison.OrdinalIgnoreCase)) return AegisGraphNodeKind.HardwareDevice;
        if (id.Contains(".installed.", StringComparison.OrdinalIgnoreCase)) return AegisGraphNodeKind.InstalledSoftware;
        if (id.Contains(".event.", StringComparison.OrdinalIgnoreCase)) return AegisGraphNodeKind.EventLogError;
        if (id.Contains(".process.", StringComparison.OrdinalIgnoreCase)) return AegisGraphNodeKind.Process;
        return AegisGraphNodeKind.SystemArea;
    }

    private static string StatusFor(IReadOnlyDictionary<string, double> latest, string metric, double threshold, string high, string normal)
    {
        return Value(latest, metric) >= threshold ? high : normal;
    }

    private static int Risk(IReadOnlyDictionary<string, double> latest, string metric, double threshold)
    {
        var value = Value(latest, metric);
        if (threshold <= 0 || value <= 0)
        {
            return 0;
        }

        return value >= threshold ? Math.Clamp((int)Math.Round(10 + (value / threshold * 8)), 10, 30) : 0;
    }

    private static double Value(IReadOnlyDictionary<string, double> latest, string metric)
    {
        return latest.TryGetValue(metric, out var value) ? value : 0;
    }

    private static IReadOnlyDictionary<string, string> Metrics(string key, string value)
    {
        return new Dictionary<string, string> { [key] = value };
    }
}
