using CommunityToolkit.Mvvm.ComponentModel;
using ScreenTimeTracker.Data;

namespace ScreenTimeTracker.ViewModels;

public partial class PageViewModel: ViewModelBase
{
    [ObservableProperty] private PageNames _pageNames;
}