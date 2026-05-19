using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Services;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public sealed class AppProfilesViewModel : ViewModelBase
{
    private readonly AppProfileService _profileService;
    private AppProfile? _selectedProfile;
    private string _status = "Profiles save reversible preferences and use rollback-aware power-plan changes.";

    public AppProfilesViewModel(AppProfileService profileService)
    {
        _profileService = profileService;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ApplyCommand = new AsyncRelayCommand(ApplyAsync, () => SelectedProfile is not null);
    }

    public override string Title => "App Profiles";
    public ObservableCollection<AppProfile> Profiles { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand ApplyCommand { get; }

    public AppProfile? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (SetProperty(ref _selectedProfile, value))
            {
                (ApplyCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public async Task RefreshAsync()
    {
        Profiles.ReplaceWith(await _profileService.GetProfilesAsync());
        Status = $"Loaded {Profiles.Count} profile(s).";
    }

    private async Task ApplyAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        if (MessageBox.Show($"Apply {SelectedProfile.Name}? Any system changes are dry-run or rollback-aware.", "Aegis Profile Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            Status = "Profile apply cancelled.";
            return;
        }

        Status = await _profileService.ApplyAsync(SelectedProfile);
        await RefreshAsync();
    }
}
