using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Api;

public sealed class InternalApiGateway
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public InternalApiGateway(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string MessagesFile => Path.Combine(_paths.Architecture, "internal-message-queue.json");

    public async Task<AegisInternalMessage> EnqueueAsync(
        AegisInternalMessageKind kind,
        string sourceLayer,
        string targetLayer,
        string contract,
        IReadOnlyDictionary<string, string> payload,
        bool requiresAcknowledgement = true,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var message = new AegisInternalMessage(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, sourceLayer, targetLayer, contract, payload, requiresAcknowledgement);
        var messages = (await LoadAsync(cancellationToken)).ToList();
        messages.Insert(0, message);
        await _store.WriteAsync(MessagesFile, messages.Take(500).ToList(), cancellationToken);
        return message;
    }

    public async Task<IReadOnlyList<AegisInternalMessage>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<List<AegisInternalMessage>>(MessagesFile, cancellationToken) ?? [];
    }

    public IReadOnlyList<string> ValidateMessage(AegisInternalMessage message, IEnumerable<AegisServiceContract> contracts)
    {
        var issues = new List<string>();
        if (string.IsNullOrWhiteSpace(message.SourceLayer)) issues.Add("Message source layer is required.");
        if (string.IsNullOrWhiteSpace(message.TargetLayer)) issues.Add("Message target layer is required.");
        if (!contracts.Any(contract => contract.Id.Equals(message.Contract, StringComparison.OrdinalIgnoreCase))) issues.Add($"Unknown service contract: {message.Contract}.");
        if (message.Payload.Count == 0 && message.Kind != AegisInternalMessageKind.Query) issues.Add("Non-query messages should carry explicit payload metadata.");
        return issues;
    }
}
