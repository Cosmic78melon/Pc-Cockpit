using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.Factory;

namespace ScreenTimeTracker.ViewModels;

public partial class MainWindowViewModel : PageViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HomePageIsActive))]
    [NotifyPropertyChangedFor(nameof(ActivityPageIsActive))]
    [NotifyPropertyChangedFor(nameof(IsSettingsPageActive))]
    public PageViewModel _currentPage;


    // Active Status
    public bool HomePageIsActive => CurrentPage.PageNames == PageNames.Home;
    public bool ActivityPageIsActive => CurrentPage.PageNames == PageNames.Activity;
    public bool IsSettingsPageActive => CurrentPage?.PageNames == PageNames.Settings;
    
    public PageFactory _pageFactory;
    public MainWindowViewModel(PageFactory pageFactory)
    {
        _pageFactory = pageFactory;
        GotoHomePage();
    }

    [RelayCommand] void GotoHomePage() => CurrentPage = _pageFactory.GetPageViewModel(PageNames.Home);

    [RelayCommand] void GotoActivityPage() => CurrentPage = _pageFactory.GetPageViewModel(PageNames.Activity);

    [RelayCommand] void GotoSettingsPage() => CurrentPage = _pageFactory.GetPageViewModel(PageNames.Settings);
}