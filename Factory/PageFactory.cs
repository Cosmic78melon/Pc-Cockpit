using System;
using Pc_Cockpit.Data;
using Pc_Cockpit.ViewModels;

namespace Pc_Cockpit.Factory;

public class PageFactory
{
    private readonly Func<PageNames, PageViewModel> _pageFactory;

    public PageFactory(Func<PageNames, PageViewModel> factory)
    {
        _pageFactory = factory;
    }
    
    public PageViewModel GetPageViewModel(PageNames pageName) => _pageFactory.Invoke(pageName);
}