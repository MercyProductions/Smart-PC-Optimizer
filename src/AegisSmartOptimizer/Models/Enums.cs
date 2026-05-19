namespace AegisSmartOptimizer.Models;

public enum RecommendationSeverity
{
    Critical,
    Warning,
    Suggested,
    Optional
}

public enum RiskLevel
{
    Low,
    Medium,
    High
}

public enum CleanupCategoryKind
{
    UserTemp,
    WindowsTemp,
    RecycleBin,
    CrashDumps,
    WindowsErrorReports,
    DeliveryOptimization,
    ThumbnailCache,
    DirectXShaderCache,
    BrowserCache,
    Privacy
}

public enum StartupSourceKind
{
    RegistryRun,
    StartupFolder,
    ScheduledTask
}

public enum RollbackActionKind
{
    StartupRegistryRestore,
    StartupFolderRestore,
    ScheduledTaskEnable,
    ServiceStartupRestore,
    PowerPlanRestore,
    PrivacyRegistryRestore
}
