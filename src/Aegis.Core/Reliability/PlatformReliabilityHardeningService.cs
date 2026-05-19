using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Reliability;

public sealed class PlatformReliabilityHardeningService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public PlatformReliabilityHardeningService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string GuardsFile => Path.Combine(_paths.Reliability, "platform-reliability-guards.json");
    private string ValidationFile => Path.Combine(_paths.Reliability, "state-validation-results.json");

    public async Task<IReadOnlyList<AegisReliabilityGuard>> LoadGuardsAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var guards = new List<AegisReliabilityGuard>
        {
            Guard(AegisReliabilityGuardKind.CrashResilience, "UI and service hosts", "Wrap subsystem refresh in bounded async operations and persist last known good state.", "Restart affected module, keep service state, and show recovery banner.", 82),
            Guard(AegisReliabilityGuardKind.CorruptionResistance, "Local data stores", "Use schema versions, integrity checks, JSON fallback snapshots, and idempotent migrations.", "Quarantine corrupt store and rebuild from snapshots.", 84),
            Guard(AegisReliabilityGuardKind.FailedUpdateRecovery, "Updater", "Keep previous version metadata and release channel rollback plan.", "Rollback to previous package metadata before activation.", 78),
            Guard(AegisReliabilityGuardKind.PluginIsolation, "Plugins", "Run plugins through capability registration, permission validation, and isolation metadata.", "Disable offending plugin and preserve event evidence.", 86),
            Guard(AegisReliabilityGuardKind.Watchdog, "Runtime core", "Heartbeat runtime capabilities and flag stale components.", "Degrade capability state and delay automation.", 80),
            Guard(AegisReliabilityGuardKind.StateValidation, "Platform state", "Validate message queues, migrations, rollback chains, and snapshot freshness.", "Create diagnostic bundle and suggest repair workflow.", 83)
        };

        await _store.WriteAsync(GuardsFile, guards, cancellationToken);
        return guards;
    }

    public async Task<IReadOnlyList<AegisStateValidationResult>> ValidateStateAsync(
        IEnumerable<AegisDataStoreDescriptor> stores,
        IEnumerable<AegisInternalMessage> messages,
        IEnumerable<AegisRollbackChain> rollbackChains,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var results = new List<AegisStateValidationResult>();
        results.AddRange(stores.Select(store => new AegisStateValidationResult(
            $"validation.store.{store.Name}",
            DateTimeOffset.Now,
            store.Name,
            store.IntegrityStatus.Contains("Healthy", StringComparison.OrdinalIgnoreCase),
            store.IntegrityStatus.Contains("Healthy", StringComparison.OrdinalIgnoreCase) ? [] : [$"Store integrity is {store.IntegrityStatus}."],
            "Run idempotent migrations and rebuild indexes from JSON snapshots if needed.",
            false)));

        var unknownMessages = messages.Count(message => string.IsNullOrWhiteSpace(message.Contract));
        results.Add(new AegisStateValidationResult(
            "validation.messages",
            DateTimeOffset.Now,
            "Internal message queue",
            unknownMessages == 0,
            unknownMessages == 0 ? [] : [$"{unknownMessages} message(s) have missing contracts."],
            "Reject malformed messages and keep the event log for diagnosis.",
            false));

        var rollbackReady = rollbackChains.Any(chain => chain.Status.Contains("Ready", StringComparison.OrdinalIgnoreCase) || chain.Status.Contains("Available", StringComparison.OrdinalIgnoreCase));
        results.Add(new AegisStateValidationResult(
            "validation.rollback",
            DateTimeOffset.Now,
            "Rollback chains",
            rollbackReady,
            rollbackReady ? [] : ["No ready rollback chain was found."],
            "Create a checkpoint before allowing risky repair or automation flows.",
            true));

        await _store.WriteAsync(ValidationFile, results, cancellationToken);
        return results;
    }

    private static AegisReliabilityGuard Guard(AegisReliabilityGuardKind kind, string scope, string strategy, string recovery, int confidence)
    {
        return new AegisReliabilityGuard($"guard.{kind.ToString().ToLowerInvariant()}", kind, scope, strategy, recovery, confidence, true);
    }
}
