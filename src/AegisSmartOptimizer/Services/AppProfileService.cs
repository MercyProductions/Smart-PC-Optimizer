using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class AppProfileService
{
    private readonly AppDataStore _store;
    private readonly PowerPlanService _powerPlanService;
    private readonly LoggingService _logger;

    public AppProfileService(AppDataStore store, PowerPlanService powerPlanService, LoggingService logger)
    {
        _store = store;
        _powerPlanService = powerPlanService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AppProfile>> GetProfilesAsync()
    {
        var settings = await _store.LoadSettingsAsync();
        var profiles = BuildProfiles();
        foreach (var profile in profiles)
        {
            profile.IsActive = profile.Id.Equals(settings.ActiveProfileId, StringComparison.OrdinalIgnoreCase);
        }

        return profiles;
    }

    public async Task<string> ApplyAsync(AppProfile profile)
    {
        var settings = await _store.LoadSettingsAsync();
        settings.ActiveProfileId = profile.Id;

        var powerResult = profile.Id switch
        {
            "gaming" or "maximum-performance" => await _powerPlanService.EnableGamingModeAsync(settings.DryRunMode),
            "low-power" => "Low-power profile selected. Aegis records the preference; Windows power saver switching is left to Windows Settings for now.",
            _ => "Profile preference saved without power plan changes."
        };

        await _store.SaveSettingsAsync(settings);
        await _store.AddHistoryAsync(new HistoryRecord
        {
            Action = $"Applied profile: {profile.Name}",
            Category = "App Profiles",
            Details = powerResult,
            HasRollback = profile.Id is "gaming" or "maximum-performance"
        });
        await _logger.InfoAsync($"Profile applied: {profile.Name}. {powerResult}");
        return powerResult;
    }

    private static List<AppProfile> BuildProfiles()
    {
        return
        [
            new AppProfile
            {
                Id = "gaming",
                Name = "Gaming profile",
                Description = "Prioritizes stable game launches, power plan performance, anti-cheat awareness, and low background noise.",
                TargetPowerPlan = "High Performance or Ultimate Performance when available",
                NotificationMode = "Minimize interruption reminders",
                MaintenanceBehavior = "Suggest only; never close apps unless approved",
                ReversibleSettings = ["Previous power plan", "Closed approved app list", "Profile preference"],
                RecommendedActions = ["Run Gaming Readiness report", "Review anti-cheat risks", "Close only approved apps"]
            },
            new AppProfile
            {
                Id = "work",
                Name = "Work profile",
                Description = "Keeps reliability and update/security posture ahead of aggressive performance tuning.",
                TargetPowerPlan = "Balanced",
                NotificationMode = "Critical alerts only during focus work",
                MaintenanceBehavior = "Weekly safe scan reminders",
                ReversibleSettings = ["Profile preference", "Notification behavior"],
                RecommendedActions = ["Watch Windows Update", "Keep repair tools conservative"]
            },
            new AppProfile
            {
                Id = "development",
                Name = "Development profile",
                Description = "Understands runtimes, local services, hypervisors, and higher idle process counts as normal.",
                TargetPowerPlan = "Balanced or High Performance",
                NotificationMode = "Show runtime/readiness alerts",
                MaintenanceBehavior = "Learn ignored developer tools",
                ReversibleSettings = ["Profile preference", "Ignored process learning"],
                RecommendedActions = ["Check .NET/VC++ runtimes", "Treat Docker/VM services as expected if ignored"]
            },
            new AppProfile
            {
                Id = "low-power",
                Name = "Low-power laptop profile",
                Description = "Favors battery life, low idle CPU, and storage health without background changes.",
                TargetPowerPlan = "Windows power saver or balanced",
                NotificationMode = "Battery-conscious reminders",
                MaintenanceBehavior = "Suggest cleanup, avoid heavy scans while on battery",
                ReversibleSettings = ["Profile preference", "Notification behavior"],
                RecommendedActions = ["Watch idle CPU", "Reduce startup apps"]
            },
            new AppProfile
            {
                Id = "maximum-performance",
                Name = "Maximum performance profile",
                Description = "Uses performance power plans and highlights every startup/process drag for review.",
                TargetPowerPlan = "Ultimate Performance if available",
                NotificationMode = "Performance alerts visible",
                MaintenanceBehavior = "Suggest high-impact fixes first",
                ReversibleSettings = ["Previous power plan", "Profile preference"],
                RecommendedActions = ["Run Startup Performance report", "Review high impact services manually"]
            }
        ];
    }
}
