using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pc_Cockpit.Data;
using Pc_Cockpit.Factory;

namespace Pc_Cockpit.ViewModels;

public partial class MainWindowViewModel : PageViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HomePageIsActive))]
    [NotifyPropertyChangedFor(nameof(ActivityPageIsActive))]
    [NotifyPropertyChangedFor(nameof(IsSettingsPageActive))]
    public PageViewModel _currentPage;
    
    [ObservableProperty] public string _title = string.Empty;


    // Active Status
    public bool HomePageIsActive => CurrentPage.PageNames == PageNames.Home;
    public bool ActivityPageIsActive => CurrentPage.PageNames == PageNames.Activity;
    public bool IsSettingsPageActive => CurrentPage?.PageNames == PageNames.Settings;
    
    public PageFactory _pageFactory;
    public MainWindowViewModel(PageFactory pageFactory)
    {
        _pageFactory = pageFactory;
        
        var version = Assembly.GetEntryAssembly()?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        Title = $"PC Cockpit  {version?.Split('+')[0]}";
        GotoHomePage();
    }

    [RelayCommand] void GotoHomePage() => CurrentPage = _pageFactory.GetPageViewModel(PageNames.Home);

    [RelayCommand] void GotoActivityPage() => CurrentPage = _pageFactory.GetPageViewModel(PageNames.Activity);

    [RelayCommand] void GotoSettingsPage() => CurrentPage = _pageFactory.GetPageViewModel(PageNames.Settings);
}