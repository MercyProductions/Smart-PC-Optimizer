using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class LocalAiRecommendationService
{
    private readonly AppDataStore _store;
    private readonly PredictiveHealthService _predictiveHealthService;

    public LocalAiRecommendationService(AppDataStore store, PredictiveHealthService predictiveHealthService)
    {
        _store = store;
        _predictiveHealthService = predictiveHealthService;
    }

    public async Task<IReadOnlyList<Recommendation>> RankAsync(ScanReport? latestReport = null)
    {
        var settings = await _store.LoadSettingsAsync();
        var predictions = await _predictiveHealthService.AnalyzeAsync();
        var recommendations = new List<Recommendation>();

        if (latestReport is not null)
        {
            recommendations.AddRange(latestReport.Recommendations.Select(r => CloneWithLearning(r, settings)));
        }

        recommendations.AddRange(predictions.Select(p => new Recommendation
        {
            Severity = p.Severity,
            Category = "Predictive",
            Problem = p.Signal,
            WhyItMatters = p.RiskAssessment,
            SuggestedFix = p.PreventativeAction,
            RiskLevel = p.Severity == RecommendationSeverity.Critical ? RiskLevel.High : RiskLevel.Medium,
            Reversible = true,
            ConfirmationRequired = true,
            ImpactScore = p.Confidence
        }));

        if (settings.IgnoredProcesses.Count > 0)
        {
            recommendations.Add(new Recommendation
            {
                Severity = RecommendationSeverity.Optional,
                Category = "Learning",
                Problem = "Ignored items are reducing recommendation noise.",
                WhyItMatters = "Local learning keeps expected tools from being treated as repeated problems.",
                SuggestedFix = "Review Settings if an ignored process should be watched again.",
                RiskLevel = RiskLevel.Low,
                Reversible = true,
                ConfirmationRequired = false,
                ImpactScore = 20
            });
        }

        return recommendations
            .GroupBy(r => $"{r.Category}:{r.Problem}", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(r => r.ImpactScore).First())
            .OrderByDescending(r => r.ImpactScore)
            .ThenBy(r => r.RiskLevel)
            .ToList();
    }

    private static Recommendation CloneWithLearning(Recommendation recommendation, AppSettings settings)
    {
        var ignoredMatch = settings.IgnoredProcesses.Any(ignored =>
            recommendation.Problem.Contains(ignored, StringComparison.OrdinalIgnoreCase) ||
            recommendation.SuggestedFix.Contains(ignored, StringComparison.OrdinalIgnoreCase));

        return new Recommendation
        {
            Severity = ignoredMatch ? RecommendationSeverity.Optional : recommendation.Severity,
            Category = recommendation.Category,
            Problem = recommendation.Problem,
            WhyItMatters = ignoredMatch
                ? $"{recommendation.WhyItMatters} Aegis lowered this because it matches your ignore list."
                : recommendation.WhyItMatters,
            SuggestedFix = recommendation.SuggestedFix,
            RiskLevel = recommendation.RiskLevel,
            Reversible = recommendation.Reversible,
            ConfirmationRequired = recommendation.ConfirmationRequired,
            ImpactScore = ignoredMatch ? Math.Max(0, recommendation.ImpactScore - 30) : recommendation.ImpactScore
        };
    }
}
