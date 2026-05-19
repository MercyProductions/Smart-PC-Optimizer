using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Architecture;

public sealed class DocumentationIndexService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public DocumentationIndexService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string DocsFile => Path.Combine(_paths.Architecture, "documentation-index.json");

    public async Task<IReadOnlyList<AegisDocumentationTopic>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var docs = new List<AegisDocumentationTopic>
        {
            Topic(AegisDocumentationKind.Architecture, "Internal Architecture", "docs/architecture/platform-architecture.md", "Engineers", ["project layers", "service boundaries", "message contracts"]),
            Topic(AegisDocumentationKind.PluginSdk, "Plugin SDK", "docs/plugin-sdk/plugin-sdk.md", "Plugin developers", ["capability registration", "permissions", "isolation", "sample interfaces"]),
            Topic(AegisDocumentationKind.RepairWorkflow, "Repair Workflows", "docs/repair/repair-workflows.md", "Technicians", ["validation", "simulation", "execution", "verification", "rollback"]),
            Topic(AegisDocumentationKind.Troubleshooting, "Troubleshooting", "docs/troubleshooting/troubleshooting.md", "Support", ["failed updates", "corrupt stores", "plugin quarantine", "diagnostic bundles"]),
            Topic(AegisDocumentationKind.UserGuide, "User Guide", "docs/user/user-guide.md", "Users", ["Command Center", "safe optimization", "privacy", "rollback", "reports"])
        };

        await _store.WriteAsync(DocsFile, docs, cancellationToken);
        return docs;
    }

    private static AegisDocumentationTopic Topic(AegisDocumentationKind kind, string title, string path, string audience, IReadOnlyList<string> covers)
    {
        return new AegisDocumentationTopic($"docs.{kind.ToString().ToLowerInvariant()}", kind, title, path, audience, covers);
    }
}
