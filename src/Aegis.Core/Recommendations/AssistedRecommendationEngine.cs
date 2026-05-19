using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Recommendations;

public sealed class AssistedRecommendationEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public AssistedRecommendationEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string IgnoredFile => Path.Combine(_paths.Intelligence, "ignored-recommendations.json");

    public async Task<IReadOnlyList<AegisAssistedRecommendation>> GenerateAsync(
        IEnumerable<AegisRootCauseChain> chains,
        IEnumerable<AegisDiagnosticWorkflow> workflows,
        AegisHealthProfile profile,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var ignored = await LoadIgnoredAsync(cancellationToken);
        var recommendations = new List<AegisAssistedRecommendation>();

        foreach (var chain in chains)
        {
            var id = $"recommendation.{chain.Id}";
            recommendations.Add(new AegisAssistedRecommendation(
                id,
                chain.Title,
                Explain(chain),
                WhyItMatters(chain),
                ProfileAwareFix(chain, profile),
                CategoryFor(chain),
                PriorityFor(chain.ImpactScore),
                RiskFor(chain),
                chain.Reversible,
                chain.RequiresConfirmation,
                ApplyProfileWeight(chain.ImpactScore, chain, profile),
                chain.Id,
                ignored.Contains(id, StringComparer.OrdinalIgnoreCase)));
        }

        foreach (var workflow in workflows.Where(workflow => recommendations.All(rec => !rec.SourceChainId.Contains(workflow.Id, StringComparison.OrdinalIgnoreCase))))
        {
            var id = $"recommendation.{workflow.Id}";
            recommendations.Add(new AegisAssistedRecommendation(
                id,
                workflow.Problem,
                workflow.Summary,
                "A diagnostic workflow reduces guesswork by validating evidence before any repair or optimization.",
                $"Run the {workflow.Problem} workflow in preview mode and review every step before confirming changes.",
                "Diagnostic Workflow",
                PriorityFor(workflow.ConfidenceScore / 3),
                "Low",
                true,
                workflow.Steps.Any(step => step.RequiresConfirmation),
                Math.Clamp(workflow.ConfidenceScore / 3, 8, 30),
                workflow.Id,
                ignored.Contains(id, StringComparer.OrdinalIgnoreCase)));
        }

        return recommendations
            .OrderBy(rec => rec.Ignored)
            .ThenByDescending(rec => rec.ImpactScore)
            .ThenBy(rec => rec.Title)
            .ToList();
    }

    public async Task<IReadOnlyList<string>> LoadIgnoredAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<List<string>>(IgnoredFile, cancellationToken) ?? [];
    }

    public async Task IgnoreAsync(string recommendationId, CancellationToken cancellationToken = default)
    {
        var ignored = (await LoadIgnoredAsync(cancellationToken)).ToList();
        if (ignored.Any(id => id.Equals(recommendationId, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        ignored.Add(recommendationId);
        await _store.WriteAsync(IgnoredFile, ignored.OrderBy(id => id).ToList(), cancellationToken);
    }

    private static string Explain(AegisRootCauseChain chain)
    {
        return $"{chain.Summary} Evidence: {chain.Evidence}.";
    }

    private static string WhyItMatters(AegisRootCauseChain chain)
    {
        if (chain.Id.Contains("driver", StringComparison.OrdinalIgnoreCase) || chain.Id.Contains("gpu", StringComparison.OrdinalIgnoreCase))
        {
            return "Stability and hardware-related symptoms can cause crashes or data loss if they are handled like simple cleanup.";
        }

        if (chain.Id.Contains("update", StringComparison.OrdinalIgnoreCase))
        {
            return "Broken update dependencies can leave security patches, runtime fixes, and repair components unavailable.";
        }

        if (chain.Id.Contains("startup", StringComparison.OrdinalIgnoreCase))
        {
            return "Startup load affects sign-in time, idle disk pressure, and the first few minutes of responsiveness.";
        }

        if (chain.Id.Contains("browser", StringComparison.OrdinalIgnoreCase))
        {
            return "RAM pressure from browser workload is best fixed at the source instead of disabling unrelated system components.";
        }

        return "Connected symptoms usually need a targeted workflow, not a broad cleaner action.";
    }

    private static string ProfileAwareFix(AegisRootCauseChain chain, AegisHealthProfile profile)
    {
        var fix = chain.SuggestedAction;
        if (profile.Kind == AegisHealthProfileKind.GamingStability && chain.Id.Contains("gaming", StringComparison.OrdinalIgnoreCase))
        {
            return $"{fix} Use the Gaming Stability profile so background suppression stays reversible.";
        }

        if (profile.Kind == AegisHealthProfileKind.LaptopBattery && chain.Id.Contains("startup", StringComparison.OrdinalIgnoreCase))
        {
            return $"{fix} Prefer delayed startup and background limits over high-performance power changes.";
        }

        return fix;
    }

    private static string CategoryFor(AegisRootCauseChain chain)
    {
        if (chain.Id.Contains("startup", StringComparison.OrdinalIgnoreCase)) return "Startup";
        if (chain.Id.Contains("browser", StringComparison.OrdinalIgnoreCase)) return "Memory";
        if (chain.Id.Contains("gpu", StringComparison.OrdinalIgnoreCase) || chain.Id.Contains("gaming", StringComparison.OrdinalIgnoreCase)) return "Gaming";
        if (chain.Id.Contains("update", StringComparison.OrdinalIgnoreCase)) return "Repair";
        if (chain.Id.Contains("driver", StringComparison.OrdinalIgnoreCase)) return "Stability";
        return "System Intelligence";
    }

    private static string PriorityFor(int impactScore)
    {
        if (impactScore >= 28) return "Critical";
        if (impactScore >= 20) return "Warning";
        if (impactScore >= 12) return "Suggested";
        return "Optional";
    }

    private static string RiskFor(AegisRootCauseChain chain)
    {
        if (!chain.Reversible) return "Advanced";
        return chain.RequiresConfirmation ? "Moderate" : "Low";
    }

    private static int ApplyProfileWeight(int impact, AegisRootCauseChain chain, AegisHealthProfile profile)
    {
        var category = CategoryFor(chain);
        var weight = profile.Weights.TryGetValue(category, out var value) ? value : 1;
        return Math.Clamp((int)Math.Round(impact * weight), 5, 40);
    }
}
