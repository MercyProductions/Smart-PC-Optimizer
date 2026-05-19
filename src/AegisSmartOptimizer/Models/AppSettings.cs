using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class AppSettings : ObservableObject
{
    private bool _autoScanEnabled;
    private bool _createRestorePointBeforeChanges = true;
    private bool _verboseLogging = true;
    private bool _safeModeOnly = true;
    private bool _dryRunMode = true;
    private bool _weeklySafeScanEnabled;
    private bool _cleanupReminderEnabled = true;
    private bool _notificationsEnabled = true;
    private bool _allowApprovedAutoCleanup;
    private bool _smartMaintenanceModeEnabled = true;
    private string _activeProfileId = "balanced";
    private string _themeAccentColor = "#3EA6FF";

    public bool AutoScanEnabled
    {
        get => _autoScanEnabled;
        set => SetProperty(ref _autoScanEnabled, value);
    }

    public bool CreateRestorePointBeforeChanges
    {
        get => _createRestorePointBeforeChanges;
        set => SetProperty(ref _createRestorePointBeforeChanges, value);
    }

    public bool VerboseLogging
    {
        get => _verboseLogging;
        set => SetProperty(ref _verboseLogging, value);
    }

    public bool SafeModeOnly
    {
        get => _safeModeOnly;
        set => SetProperty(ref _safeModeOnly, value);
    }

    public bool DryRunMode
    {
        get => _dryRunMode;
        set => SetProperty(ref _dryRunMode, value);
    }

    public bool WeeklySafeScanEnabled
    {
        get => _weeklySafeScanEnabled;
        set => SetProperty(ref _weeklySafeScanEnabled, value);
    }

    public bool CleanupReminderEnabled
    {
        get => _cleanupReminderEnabled;
        set => SetProperty(ref _cleanupReminderEnabled, value);
    }

    public bool NotificationsEnabled
    {
        get => _notificationsEnabled;
        set => SetProperty(ref _notificationsEnabled, value);
    }

    public bool AllowApprovedAutoCleanup
    {
        get => _allowApprovedAutoCleanup;
        set => SetProperty(ref _allowApprovedAutoCleanup, value);
    }

    public bool SmartMaintenanceModeEnabled
    {
        get => _smartMaintenanceModeEnabled;
        set => SetProperty(ref _smartMaintenanceModeEnabled, value);
    }

    public string ActiveProfileId
    {
        get => _activeProfileId;
        set => SetProperty(ref _activeProfileId, value);
    }

    public string ThemeAccentColor
    {
        get => _themeAccentColor;
        set => SetProperty(ref _themeAccentColor, value);
    }

    public List<string> IgnoredProcesses { get; set; } = [];
    public List<CleanupCategoryKind> EnabledCleanupCategories { get; set; } =
    [
        CleanupCategoryKind.UserTemp,
        CleanupCategoryKind.WindowsTemp,
        CleanupCategoryKind.RecycleBin,
        CleanupCategoryKind.CrashDumps,
        CleanupCategoryKind.WindowsErrorReports,
        CleanupCategoryKind.DeliveryOptimization,
        CleanupCategoryKind.ThumbnailCache,
        CleanupCategoryKind.DirectXShaderCache
    ];
}
