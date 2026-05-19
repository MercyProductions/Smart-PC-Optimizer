using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Notifications;

public sealed class NotificationCenterService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public NotificationCenterService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string NotificationsFile => Path.Combine(_paths.Notifications, "notification-center.json");
    private string SnoozeFile => Path.Combine(_paths.Notifications, "snooze-rules.json");

    public async Task<IReadOnlyList<AegisNotificationItem>> BuildFromEventsAsync(
        IEnumerable<AegisEventEnvelope> events,
        IEnumerable<AegisAssistedRecommendation> recommendations,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var snoozes = await LoadSnoozeRulesAsync(cancellationToken);
        var existing = (await LoadNotificationsAsync(cancellationToken)).ToList();
        var notifications = events
            .Where(item => item.Priority >= AegisEventPriority.Info)
            .Where(item => !IsSnoozed(item, snoozes))
            .Select(EventNotification)
            .Concat(recommendations.Where(rec => !rec.Ignored && rec.Priority is "Critical" or "Warning").Take(6).Select(RecommendationNotification))
            .Concat(existing)
            .GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderByDescending(item => item.Priority)
            .ThenByDescending(item => item.CreatedAt)
            .Take(300)
            .ToList();

        await _store.WriteAsync(NotificationsFile, notifications, cancellationToken);
        return notifications;
    }

    public async Task<IReadOnlyList<AegisNotificationItem>> LoadNotificationsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<List<AegisNotificationItem>>(NotificationsFile, cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<AegisSnoozeRule>> LoadSnoozeRulesAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var rules = await _store.ReadAsync<List<AegisSnoozeRule>>(SnoozeFile, cancellationToken) ?? [];
        return rules.Where(rule => rule.ExpiresAt > DateTimeOffset.Now).ToList();
    }

    private static AegisNotificationItem EventNotification(AegisEventEnvelope envelope)
    {
        var kind = envelope.Priority switch
        {
            AegisEventPriority.Critical => AegisNotificationKind.CriticalAlert,
            AegisEventPriority.Warning => envelope.Kind == AegisEventKind.RepairSuggested ? AegisNotificationKind.RepairSuggestion : AegisNotificationKind.LiveWarning,
            AegisEventPriority.Info => AegisNotificationKind.TimelineEvent,
            _ => AegisNotificationKind.SilentRecommendation
        };

        envelope.Payload.TryGetValue("action", out var action);
        envelope.Payload.TryGetValue("prevention", out var prevention);
        return new AegisNotificationItem(
            $"notification.event.{envelope.Id}",
            envelope.PublishedAt,
            kind,
            envelope.Priority,
            envelope.Summary,
            envelope.Payload.TryGetValue("evidence", out var evidence) ? evidence : envelope.Topic,
            envelope.Id,
            null,
            false,
            action ?? prevention ?? "Open Command Center for context.");
    }

    private static AegisNotificationItem RecommendationNotification(AegisAssistedRecommendation recommendation)
    {
        var priority = recommendation.Priority == "Critical" ? AegisEventPriority.Critical : AegisEventPriority.Warning;
        return new AegisNotificationItem(
            $"notification.recommendation.{recommendation.Id}",
            DateTimeOffset.Now,
            AegisNotificationKind.SilentRecommendation,
            priority,
            recommendation.Title,
            recommendation.PlainEnglishSummary,
            recommendation.Id,
            null,
            false,
            recommendation.SuggestedFix);
    }

    private static bool IsSnoozed(AegisEventEnvelope envelope, IEnumerable<AegisSnoozeRule> snoozes)
    {
        return snoozes.Any(rule =>
            envelope.Topic.Contains(rule.Topic, StringComparison.OrdinalIgnoreCase) ||
            rule.Topic.Equals("*", StringComparison.OrdinalIgnoreCase));
    }
}
