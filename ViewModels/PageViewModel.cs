using CommunityToolkit.Mvvm.ComponentModel;
using Pc_Cockpit.Data;

namespace Pc_Cockpit.ViewModels;

public partial class PageViewModel: ViewModelBase
{
    [ObservableProperty] private PageNames _pageNames;
}