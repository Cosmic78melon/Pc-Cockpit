using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ScreenTimeTracker.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{

    [ObservableProperty] private HomePageViewModel _homePageViewModel = new();
    [ObservableProperty] private SettingsPageViewModel _settingsPageViewModel = new();
    [ObservableProperty] public ViewModelBase _currentPage;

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
    void GotoSettings()
    {
        CurrentPage = SettingsPageViewModel;
    }
}