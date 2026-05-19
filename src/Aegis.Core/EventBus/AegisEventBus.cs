using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.EventBus;

public sealed class AegisEventBus
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AegisEventBus(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string EventsFile => Path.Combine(_paths.Runtime, "event-bus-log.json");
    private string SubscriptionsFile => Path.Combine(_paths.Runtime, "event-subscriptions.json");

    public async Task<AegisEventEnvelope> PublishAsync(AegisEventEnvelope envelope, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var events = (await LoadEventsAsync(1000, cancellationToken)).ToList();
        if (!events.Any(item => item.Id.Equals(envelope.Id, StringComparison.OrdinalIgnoreCase)))
        {
            events.Insert(0, envelope);
            await _store.WriteAsync(EventsFile, events.Take(1000).ToList(), cancellationToken);
        }

        return envelope;
    }

    public async Task<IReadOnlyList<AegisEventEnvelope>> PublishFromStateAsync(
        AegisSystemStateSnapshot state,
        IEnumerable<AegisRealtimeEvent> realtimeEvents,
        IEnumerable<AegisReliabilityPattern> patterns,
        CancellationToken cancellationToken = default)
    {
        var envelopes = new List<AegisEventEnvelope>();
        if (state.OverallDeviceHealth < 80)
        {
            envelopes.Add(Envelope(AegisEventKind.MonitoringSignal, PriorityFor(state.OverallDeviceHealth), "runtime", "device.health", $"Overall device health is {state.OverallDeviceHealth}", new Dictionary<string, string> { ["score"] = state.OverallDeviceHealth.ToString() }, true));
        }

        envelopes.AddRange(realtimeEvents.Take(8).Select(item => Envelope(
            item.Kind == AegisDiagnosticEventKind.ThermalSpike ? AegisEventKind.ThermalWarning : AegisEventKind.MonitoringSignal,
            item.Severity == "Critical" ? AegisEventPriority.Critical : AegisEventPriority.Warning,
            item.Source,
            $"event.{item.Kind}",
            item.Summary,
            new Dictionary<string, string> { ["evidence"] = item.Evidence, ["action"] = item.SuggestedAction },
            item.Severity == "Critical")));

        envelopes.AddRange(patterns.Take(8).Select(pattern => Envelope(
            AegisEventKind.ModuleContext,
            pattern.RiskScore >= 75 ? AegisEventPriority.Critical : AegisEventPriority.Warning,
            "reliability",
            $"pattern.{pattern.Category}",
            pattern.Title,
            new Dictionary<string, string> { ["evidence"] = pattern.Evidence, ["prevention"] = pattern.PreventionAction },
            pattern.RiskScore >= 75)));

        foreach (var envelope in envelopes)
        {
            await PublishAsync(envelope, cancellationToken);
        }

        return await LoadEventsAsync(200, cancellationToken);
    }

    public async Task<IReadOnlyList<AegisEventEnvelope>> LoadEventsAsync(int count = 200, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var events = await _store.ReadAsync<List<AegisEventEnvelope>>(EventsFile, cancellationToken) ?? [];
        return events.OrderByDescending(item => item.PublishedAt).Take(count).ToList();
    }

    public async Task<IReadOnlyList<AegisEventSubscription>> LoadSubscriptionsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var subscriptions = await _store.ReadAsync<List<AegisEventSubscription>>(SubscriptionsFile, cancellationToken);
        if (subscriptions is { Count: > 0 })
        {
            return subscriptions;
        }

        subscriptions =
        [
            new AegisEventSubscription("sub.logger.all", "logger", "*", AegisEventPriority.Silent, "Store event in local log", true),
            new AegisEventSubscription("sub.notifications.warning", "notification-center", "*", AegisEventPriority.Warning, "Create alert or live warning", true),
            new AegisEventSubscription("sub.gaming.thermal", "gaming-module", "event.ThermalSpike", AegisEventPriority.Warning, "Recommend reversible gaming profile adjustment", true),
            new AegisEventSubscription("sub.maintenance.repair", "maintenance-center", "pattern.*", AegisEventPriority.Warning, "Create maintenance center item", true)
        ];

        await _store.WriteAsync(SubscriptionsFile, subscriptions, cancellationToken);
        return subscriptions;
    }

    private static AegisEventEnvelope Envelope(
        AegisEventKind kind,
        AegisEventPriority priority,
        string source,
        string topic,
        string summary,
        IReadOnlyDictionary<string, string> payload,
        bool acknowledgement)
    {
        var idSource = $"{kind}|{source}|{topic}|{summary}";
        return new AegisEventEnvelope(
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(idSource)))[..24].ToLowerInvariant(),
            DateTimeOffset.Now,
            kind,
            priority,
            source,
            topic,
            summary,
            payload,
            acknowledgement);
    }

    private static AegisEventPriority PriorityFor(int score)
    {
        return score < 60 ? AegisEventPriority.Critical : score < 80 ? AegisEventPriority.Warning : AegisEventPriority.Info;
    }
}
