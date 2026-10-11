using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ScreenTimeTracker.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    
    // * View Models
    [ObservableProperty] private HomePageViewModel _homePageViewModel = new();
    [ObservableProperty] private ActivityPageViewModel _activityPageViewModel = new();
    [ObservableProperty] private SettingsPageViewModel _settingsPageViewModel = new();
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HomePageIsActive))]
    [NotifyPropertyChangedFor(nameof(ActivityPageIsActive))]
    [NotifyPropertyChangedFor(nameof(SettingsPageIsActive))]
    public ViewModelBase _currentPage;
    
    // Active Status
        public bool HomePageIsActive => CurrentPage == _homePageViewModel;
        public bool ActivityPageIsActive => CurrentPage == _activityPageViewModel;
        public bool SettingsPageIsActive => CurrentPage == _settingsPageViewModel;

    public MainWindowViewModel()
    {
        CurrentPage = HomePageViewModel;
    }

    [RelayCommand]
    void GotoHomePage()
    {
        CurrentPage = HomePageViewModel;
    }

    [RelayCommand]
    void GotoActivityPage()
    {
        CurrentPage = ActivityPageViewModel;
    }

    [RelayCommand]
    void GotoSettings()
    {
        CurrentPage = SettingsPageViewModel;
    }
}