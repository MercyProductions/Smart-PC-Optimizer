using Aegis.Shared.Ecosystem;

namespace Aegis.Core.CommandCenter;

public sealed class CommandCenterService
{
    public IReadOnlyList<AegisCommandCenterSection> Build(
        AegisRuntimeCoreStatus runtime,
        AegisSystemStateSnapshot state,
        IEnumerable<AegisNotificationItem> notifications,
        IEnumerable<AegisMaintenanceCenterItem> maintenance,
        IEnumerable<AegisCrossModuleInsight> insights,
        IEnumerable<AegisResourceOrchestrationDecision> orchestration,
        IEnumerable<AegisAdvancedAutomationWorkflow> workflows)
    {
        var notificationList = notifications.ToList();
        var maintenanceList = maintenance.ToList();
        var insightList = insights.ToList();
        var orchestrationList = orchestration.ToList();
        var workflowList = workflows.ToList();

        var sections = new List<AegisCommandCenterSection>
        {
            Section("command.device", "Device Overview", $"Overall device health {state.OverallDeviceHealth}.", state.OverallDeviceHealth.ToString(), StatusForScore(state.OverallDeviceHealth), state.PreventionPriorities.FirstOrDefault() ?? "Continue monitoring.", 100 - state.OverallDeviceHealth),
            Section("command.monitoring", "Live Monitoring", $"{runtime.Components.Count} runtime capabilities connected.", runtime.OverallState.ToString(), runtime.OverallState == AegisRuntimeComponentState.Online ? "Online" : "Watch", "Review degraded runtime components before automation.", runtime.HealthScore < 85 ? 80 : 30),
            Section("command.alerts", "Alerts", $"{notificationList.Count(item => !item.Ignored)} active notification items.", notificationList.Count.ToString(), notificationList.Any(item => item.Priority == AegisEventPriority.Critical) ? "Critical" : "Ready", notificationList.FirstOrDefault()?.SuggestedAction ?? "No alert action required.", notificationList.Any(item => item.Priority == AegisEventPriority.Critical) ? 95 : 35),
            Section("command.recommendations", "Recommendations", $"{maintenanceList.Count} maintenance center items.", maintenanceList.Count.ToString(), maintenanceList.Any(item => item.RequiresConfirmation) ? "Review" : "Ready", maintenanceList.FirstOrDefault()?.NextAction ?? "No maintenance item is currently urgent.", maintenanceList.FirstOrDefault()?.PriorityScore ?? 20),
            Section("command.automation", "Automation Center", $"{workflowList.Count} advanced workflows available.", workflowList.Count(item => item.Enabled).ToString(), workflowList.Any(item => item.LastResult.Contains("Recommended", StringComparison.OrdinalIgnoreCase)) ? "Suggested" : "Ready", workflowList.FirstOrDefault(item => item.LastResult.Contains("Recommended", StringComparison.OrdinalIgnoreCase))?.LastResult ?? "Automation remains user-confirmed and reversible.", 60),
            Section("command.diagnostics", "Diagnostics Lab", $"{insightList.Count} cross-module insights.", insightList.Count.ToString(), insightList.Any(item => item.ConfidenceScore >= 85) ? "Correlated" : "Stable", insightList.FirstOrDefault()?.SuggestedCoordination ?? "No diagnostic coordination required.", insightList.FirstOrDefault()?.ConfidenceScore ?? 40),
            Section("command.performance", "Performance Analytics", $"{orchestrationList.Count} orchestration decisions.", orchestrationList.Count.ToString(), orchestrationList.Any(item => item.Kind == AegisResourceDecisionKind.DelayMaintenance) ? "Busy" : "Ready", orchestrationList.FirstOrDefault()?.RecommendedTiming ?? "Scans can run at normal priority.", orchestrationList.FirstOrDefault()?.ConfidenceScore ?? 45)
        };

        return sections.OrderByDescending(section => section.PriorityScore).ToList();
    }

    private static AegisCommandCenterSection Section(string id, string title, string summary, string metric, string status, string action, int priority)
    {
        return new AegisCommandCenterSection(id, title, summary, metric, status, action, Math.Clamp(priority, 0, 100));
    }

    private static string StatusForScore(int score)
    {
        return score >= 90 ? "Healthy" : score >= 75 ? "Watch" : score >= 60 ? "Degrading" : "At Risk";
    }
}
