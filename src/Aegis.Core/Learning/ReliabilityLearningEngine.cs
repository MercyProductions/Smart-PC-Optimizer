using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Learning;

public sealed class ReliabilityLearningEngine
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public ReliabilityLearningEngine(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string LearningFile => Path.Combine(_paths.Learning, "reliability-learning.json");

    public async Task<IReadOnlyList<AegisReliabilityLearningRecord>> LearnAsync(
        IEnumerable<AegisAssistedRecommendation> recommendations,
        IEnumerable<AegisSnapshotDiff> diffs,
        IEnumerable<AegisReliabilityPattern> patterns,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var records = (await LoadAsync(cancellationToken)).ToList();
        var candidates = new List<AegisReliabilityLearningRecord>();

        candidates.AddRange(recommendations.Where(rec => rec.Ignored).Select(rec => Record(
            AegisLearningOutcome.RecommendationIgnored,
            rec.Title,
            rec.PlainEnglishSummary,
            "Lower similar recommendation priority and avoid repeating too frequently.",
            4)));

        candidates.AddRange(diffs.SelectMany(diff => diff.Changed.Where(change => change.Contains("startup", StringComparison.OrdinalIgnoreCase)).Select(change => Record(
            AegisLearningOutcome.StartupEntryReenabled,
            "Startup drift",
            change,
            "Treat re-enabled startup entries as user preference unless instability is linked.",
            5))));

        candidates.AddRange(patterns.Where(pattern => pattern.RiskScore >= 75).Select(pattern => Record(
            AegisLearningOutcome.AppCausedInstability,
            pattern.Title,
            pattern.Evidence,
            "Increase confidence for matching future reliability patterns.",
            7)));

        foreach (var candidate in candidates)
        {
            if (!records.Any(record => record.Outcome == candidate.Outcome && record.Subject.Equals(candidate.Subject, StringComparison.OrdinalIgnoreCase) && record.Evidence.Equals(candidate.Evidence, StringComparison.OrdinalIgnoreCase)))
            {
                records.Insert(0, candidate);
            }
        }

        await _store.WriteAsync(LearningFile, records.Take(500).ToList(), cancellationToken);
        return records.Take(200).ToList();
    }

    public async Task<IReadOnlyList<AegisReliabilityLearningRecord>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        return await _store.ReadAsync<List<AegisReliabilityLearningRecord>>(LearningFile, cancellationToken) ?? [];
    }

    private static AegisReliabilityLearningRecord Record(AegisLearningOutcome outcome, string subject, string evidence, string adaptation, int weight)
    {
        return new AegisReliabilityLearningRecord(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, outcome, subject, evidence, adaptation, weight);
    }
}
