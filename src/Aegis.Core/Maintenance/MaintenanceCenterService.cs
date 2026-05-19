using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Maintenance;

public sealed class MaintenanceCenterService
{
    public IReadOnlyList<AegisMaintenanceCenterItem> Build(
        AegisSystemStateSnapshot state,
        IEnumerable<AegisReliabilityPattern> patterns,
        IEnumerable<AegisLayeredRepairFlow> repairFlows,
        IEnumerable<AegisAssistedRecommendation> recommendations,
        IEnumerable<AegisLocalAutomationRule> rules,
        IEnumerable<AegisStorageIntelligenceFinding> storageFindings,
        IEnumerable<AegisDiagnosticBundleManifest> bundles,
        IEnumerable<AegisRecoveryCheckpoint> checkpoints)
    {
        var items = new List<AegisMaintenanceCenterItem>();

        items.Add(new AegisMaintenanceCenterItem(
            "maintenance.overall-health",
            AegisMaintenanceItemKind.HealthHistory,
            "Overall Device Health",
            state.OverallDeviceHealth >= 85 ? "Healthy" : state.OverallDeviceHealth >= 70 ? "Watch" : "At Risk",
            $"Overall device health: {state.OverallDeviceHealth}",
            state.PreventionPriorities.FirstOrDefault() ?? "Continue monitoring.",
            false,
            100 - state.OverallDeviceHealth));

        items.AddRange(patterns.Select(pattern => new AegisMaintenanceCenterItem(
            $"maintenance.pattern.{pattern.Id}",
            AegisMaintenanceItemKind.DeviceInsight,
            pattern.Title,
            pattern.Confidence,
            pattern.Evidence,
            pattern.PreventionAction,
            false,
            pattern.RiskScore)));

        items.AddRange(repairFlows.Select(flow => new AegisMaintenanceCenterItem(
            $"maintenance.repair.{flow.Id}",
            AegisMaintenanceItemKind.Repair,
            flow.Name,
            flow.RequiresConfirmation ? "Confirmation Required" : "Ready",
            flow.Issue,
            flow.Stages.FirstOrDefault(stage => stage.Stage == AegisRepairStageKind.ValidateIssue)?.Purpose ?? "Open repair flow.",
            flow.RequiresConfirmation,
            flow.RequiresAdministrator ? 85 : 65)));

        items.AddRange(recommendations.Where(rec => !rec.Ignored).Take(6).Select(rec => new AegisMaintenanceCenterItem(
            $"maintenance.recommendation.{rec.Id}",
            AegisMaintenanceItemKind.Recommendation,
            rec.Title,
            rec.Priority,
            rec.PlainEnglishSummary,
            rec.SuggestedFix,
            rec.RequiresConfirmation,
            rec.ImpactScore)));

        items.AddRange(storageFindings.Take(5).Select(finding => new AegisMaintenanceCenterItem(
            $"maintenance.storage.{finding.Id}",
            AegisMaintenanceItemKind.Cleanup,
            $"{finding.Kind}: {finding.Target}",
            finding.RiskLevel,
            finding.Evidence,
            finding.Recommendation,
            true,
            finding.RiskLevel == "High" ? 80 : 40)));

        items.AddRange(rules.Where(rule => rule.Enabled && rule.LastResult.Contains("queued", StringComparison.OrdinalIgnoreCase)).Select(rule => new AegisMaintenanceCenterItem(
            $"maintenance.rule.{rule.Id}",
            AegisMaintenanceItemKind.Monitoring,
            rule.Name,
            "Triggered",
            rule.LastResult,
            $"{rule.Action} is recommendation-only until confirmed.",
            rule.RequiresConfirmation,
            rule.Priority == AegisTaskPriority.Critical ? 90 : 60)));

        items.AddRange(bundles.Take(3).Select(bundle => new AegisMaintenanceCenterItem(
            $"maintenance.bundle.{bundle.Id}",
            AegisMaintenanceItemKind.DiagnosticBundle,
            bundle.Name,
            "Generated",
            bundle.Summary,
            "Review the local bundle before sharing it with support.",
            false,
            30)));

        items.AddRange(checkpoints.Take(3).Select(checkpoint => new AegisMaintenanceCenterItem(
            $"maintenance.rollback.{checkpoint.Id}",
            AegisMaintenanceItemKind.Rollback,
            checkpoint.Name,
            checkpoint.Status,
            checkpoint.Scope,
            "Use rollback center if verification fails or the user requests undo.",
            true,
            45)));

        return items
            .OrderByDescending(item => item.PriorityScore)
            .ThenBy(item => item.Title)
            .Take(40)
            .ToList();
    }
}
