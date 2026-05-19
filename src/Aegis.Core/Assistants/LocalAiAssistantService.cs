using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Assistants;

public sealed class LocalAiAssistantService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public LocalAiAssistantService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string AssistantFile => Path.Combine(_paths.Insights, "local-ai-assistant-responses.json");

    public async Task<IReadOnlyList<AegisLocalAssistantResponse>> GenerateAsync(
        IEnumerable<AegisDeviceInsight> insights,
        IEnumerable<AegisAssistedRecommendation> recommendations,
        AegisStabilityAnalytics stability,
        IEnumerable<AegisRepairIntelligenceItem> repairIntelligence,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var insightList = insights.ToList();
        var recommendationList = recommendations.ToList();
        var repairList = repairIntelligence.ToList();
        var responses = new List<AegisLocalAssistantResponse>();

        var topInsight = insightList.OrderByDescending(item => item.ImpactScore).FirstOrDefault();
        if (topInsight is not null)
        {
            responses.Add(Response(
                AegisLocalAssistantKind.PlainEnglishTranslator,
                topInsight.Title,
                topInsight.PlainEnglish,
                $"In plain English: {topInsight.PlainEnglish} Evidence: {topInsight.Evidence} The safest next step is: {topInsight.SuggestedAction}",
                [topInsight.Id]));
        }

        var topRecommendation = recommendationList.OrderByDescending(item => item.ImpactScore).FirstOrDefault(item => !item.Ignored);
        if (topRecommendation is not null)
        {
            responses.Add(Response(
                AegisLocalAssistantKind.RecommendationExplainer,
                $"Why Aegis recommends: {topRecommendation.Title}",
                topRecommendation.WhyItMatters,
                $"{topRecommendation.PlainEnglishSummary} This is ranked {topRecommendation.Priority}, risk is {topRecommendation.RiskLevel}, reversible: {topRecommendation.Reversible}.",
                [topRecommendation.Id]));
        }

        responses.Add(Response(
            AegisLocalAssistantKind.DiagnosticSummary,
            "Diagnostics summary",
            $"{stability.Events.Count} stability events, {stability.Clusters.Count} failure clusters, and {insightList.Count} device insights are currently modeled.",
            stability.Clusters.FirstOrDefault()?.LikelyCause ?? "No clustered failure pattern is active. Continue passive monitoring.",
            stability.Clusters.Select(cluster => cluster.Id).Take(4).ToList()));

        var repair = repairList.OrderByDescending(item => item.ConfidenceScore).FirstOrDefault();
        if (repair is not null)
        {
            responses.Add(Response(
                AegisLocalAssistantKind.RepairSuggestion,
                repair.RelatedRepair,
                repair.Finding,
                $"Suggested repair direction: {repair.SuggestedNextStep} Rollback preserved: {repair.RollbackPreserved}.",
                [repair.Id]));
        }

        var result = responses
            .GroupBy(item => $"{item.Kind}.{item.Title}", StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        await _store.WriteAsync(AssistantFile, result, cancellationToken);
        return result;
    }

    private static AegisLocalAssistantResponse Response(AegisLocalAssistantKind kind, string title, string summary, string plainEnglish, IReadOnlyList<string> sources)
    {
        return new AegisLocalAssistantResponse(Guid.NewGuid().ToString("N"), kind, title, summary, plainEnglish, sources, true);
    }
}
