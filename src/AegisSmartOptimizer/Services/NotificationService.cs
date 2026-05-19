using System.Media;
using System.Windows;
using AegisSmartOptimizer.Data;

namespace AegisSmartOptimizer.Services;

public sealed class NotificationService
{
    private readonly AppDataStore _store;

    public NotificationService(AppDataStore store)
    {
        _store = store;
    }

    public async Task ShowMaintenanceReminderIfDueAsync()
    {
        var settings = await _store.LoadSettingsAsync();
        if (!settings.NotificationsEnabled || (!settings.WeeklySafeScanEnabled && !settings.CleanupReminderEnabled))
        {
            return;
        }

        SystemSounds.Asterisk.Play();
        MessageBox.Show(
            "Aegis maintenance reminder: run a safe scan before making cleanup decisions. No cleanup runs automatically unless you approve it.",
            "Aegis Maintenance Reminder",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}
